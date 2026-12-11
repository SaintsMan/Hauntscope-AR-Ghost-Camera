"""Seasonal store listing for Google Play: back up the live page, publish a prepared one, roll back.

Source folder (one sub-folder per Play language):
    <src>/<lang>/title.txt, short_description.txt, full_description.txt
    <src>/<lang>/phoneScreenshots/*.png|jpg   (2-8, sorted by name)
    <src>/<lang>/featureGraphic.png|jpg       (optional, 1024x500)
    <src>/<lang>/video.txt                    (optional, YouTube URL; without it the live video is kept)

Play's listing update replaces the whole record: a body without `video` erases the promo video, so it is always sent.

Commands:
    backup   read-only: download live texts + screenshots + feature graphic of every language into --backup-root
    plan     read-only: show what would change (texts / image hashes), nothing committed
    apply    back up first, then stage texts + images and commit (needs --yes)
    restore  put a backup folder back into Play (needs --from <backup dir> and --yes)
    video    put back only the promo video links of a backup (needs --from <backup dir>; dry run without --yes)

Every edit that is not committed is deleted, so backup/plan never change the page.
"""
import argparse
import datetime
import hashlib
import json
import os
import sys
import urllib.request
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'PlayIap'))
from play_iap import Play, PlayError

UPLOAD = 'https://androidpublisher.googleapis.com/upload/androidpublisher/v3/applications/'
LIMITS = {'title': 30, 'shortDescription': 80, 'fullDescription': 4000}
FILES = {'title': 'title.txt', 'shortDescription': 'short_description.txt', 'fullDescription': 'full_description.txt'}
SUFFIXES = {'.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg'}
DEFAULT_SRC = Path(r'C:/Users/igrok/OneDrive/Desktop/LiveOps/ASO/screens/hauntscope/xmas')
DEFAULT_BACKUPS = Path(r'F:/PavkoWork/hauntscope/aso_backup')
BANNED = ['#1', 'best ', 'free', 'кращ', 'найкращ', 'безкоштов', 'beste', 'kostenlos', 'mejor', 'gratis', 'melhor', 'grátis', 'terbaik', 'gratis']


def sha256(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def saved_videos(src):
    """Video links of a source folder: <lang>/video.txt, else the listings.json a backup carries."""
    found = {}
    if (src / 'listings.json').exists():
        remote = json.loads((src / 'listings.json').read_text(encoding='utf-8'))
        found = {lang: l['video'] for lang, l in remote.items() if l.get('video')}
    for path in src.glob('*/video.txt'):
        found[path.parent.name] = path.read_text(encoding='utf-8').strip()
    return found


def read_local(src, lang):
    folder = src / lang
    listing = {'language': lang}
    for field, name in FILES.items():
        listing[field] = (folder / name).read_text(encoding='utf-8').strip()
    video = saved_videos(src).get(lang, '')
    if video:
        listing['video'] = video
    shots = sorted(p for p in (folder / 'phoneScreenshots').iterdir() if p.suffix.lower() in SUFFIXES) \
        if (folder / 'phoneScreenshots').is_dir() else []
    feature = [p for p in (folder / ('featureGraphic' + s) for s in SUFFIXES) if p.exists()][:1]
    return listing, {'phoneScreenshots': shots, 'featureGraphic': feature}


def problems_of(lang, listing, images):
    found = []
    for field, limit in LIMITS.items():
        if not 0 < len(listing[field]) <= limit:
            found.append('%s %s length %d/%d' % (lang, field, len(listing[field]), limit))
    head = (listing['title'] + ' ' + listing['shortDescription']).lower()
    for word in BANNED:
        if word in head:
            found.append('%s title/short contains "%s"' % (lang, word.strip()))
    if images['phoneScreenshots'] and not 2 <= len(images['phoneScreenshots']) <= 8:
        found.append('%s needs 2-8 phone screenshots' % lang)
    return found


def upload(play, edit, lang, kind, path):
    url = UPLOAD + play.package + '/edits/%s/listings/%s/%s?uploadType=media' % (edit, lang, kind)
    request = urllib.request.Request(url, data=Path(path).read_bytes(), method='POST')
    request.add_header('Authorization', 'Bearer ' + play._auth())
    request.add_header('Content-Type', SUFFIXES[Path(path).suffix.lower()])
    return play._send(request)


def download(url, target):
    for candidate in (url + '=s0', url):
        try:
            with urllib.request.urlopen(candidate, timeout=60) as response:
                data = response.read()
                kind = response.headers.get('Content-Type', '')
            suffix = '.png' if 'png' in kind else '.jpg'
            path = target.with_suffix(suffix)
            path.write_bytes(data)
            return path
        except urllib.error.URLError:
            continue
    raise PlayError('cannot download ' + url)


def remote_state(play, edit):
    return {l['language']: l for l in play.call('GET', '/edits/%s/listings' % edit).get('listings', [])}


def do_backup(play, edit, root):
    folder = root / datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    folder.mkdir(parents=True, exist_ok=False)
    remote = remote_state(play, edit)
    for lang, listing in remote.items():
        target = folder / lang
        (target / 'phoneScreenshots').mkdir(parents=True)
        for field, name in FILES.items():
            (target / name).write_text(listing.get(field, ''), encoding='utf-8')
        if listing.get('video'):
            (target / 'video.txt').write_text(listing['video'], encoding='utf-8')
        hashes = {}
        for kind in ('phoneScreenshots', 'featureGraphic'):
            images = play.call('GET', '/edits/%s/listings/%s/%s' % (edit, lang, kind)).get('images', [])
            for index, image in enumerate(images, 1):
                base = target / 'phoneScreenshots' / ('%02d' % index) if kind == 'phoneScreenshots' else target / 'featureGraphic'
                path = download(image['url'], base)
                hashes[str(path.relative_to(folder))] = {'play_sha256': image.get('sha256'), 'file_sha256': sha256(path)}
        (target / 'images.json').write_text(json.dumps(hashes, indent=1), encoding='utf-8')
        print('backed up %-6s %s' % (lang, listing.get('title', '')))
    (folder / 'listings.json').write_text(json.dumps(remote, ensure_ascii=False, indent=1), encoding='utf-8')
    print('backup: %s' % folder)
    return folder


def stage(play, edit, src, langs, texts_only, remote, dry):
    for lang in langs:
        listing, images = read_local(src, lang)
        current = remote.get(lang, {})
        if current.get('video'):
            listing.setdefault('video', current['video'])
        changed = [f for f in LIMITS if current.get(f, '') != listing[f]]
        if current.get('video', '') != listing.get('video', ''):
            changed.append('video')
        work = []
        for kind in ([] if texts_only else ('phoneScreenshots', 'featureGraphic')):
            files = images[kind]
            if not files:
                continue
            existing = play.call('GET', '/edits/%s/listings/%s/%s' % (edit, lang, kind)).get('images', [])
            if [i.get('sha256') for i in existing] != [sha256(f) for f in files]:
                work.append((kind, files, len(existing)))
        parts = (['texts: ' + ', '.join(changed)] if changed else []) + ['%s %d -> %d' % (k, o, len(f)) for k, f, o in work]
        print('%-6s %-6s %s | %s' % (lang, 'UPDATE' if parts else 'SAME', '; '.join(parts), listing['title']))
        if dry:
            continue
        if changed or lang not in remote:
            play.call('PUT', '/edits/%s/listings/%s' % (edit, lang), body=listing)
        for kind, files, old in work:
            if old:
                play.call('DELETE', '/edits/%s/listings/%s/%s' % (edit, lang, kind))
            for path in files:
                upload(play, edit, lang, kind, path)


def stage_videos(play, edit, videos, remote, dry):
    for lang, url in sorted(videos.items()):
        old = remote.get(lang, {}).get('video', '')
        print('%-6s %-6s video: %s -> %s' % (lang, 'SAME' if old == url else 'UPDATE', old or '(none)', url))
        if not dry and old != url and lang in remote:
            play.call('PATCH', '/edits/%s/listings/%s' % (edit, lang), body={'language': lang, 'video': url})


def commit(play, edit):
    try:
        play.call('POST', '/edits/%s:commit' % edit)
    except PlayError as error:
        if 'changesNotSentForReview' not in str(error):
            raise
        play.call('POST', '/edits/%s:commit' % edit, query={'changesNotSentForReview': 'true'})
        print('committed without sending for review: press "Send changes for review" in Play Console')


def main():
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding='utf-8')
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('command', choices=['backup', 'plan', 'apply', 'restore', 'video'])
    parser.add_argument('--package', default='com.pavko.hauntscope')
    parser.add_argument('--key', default=os.environ.get('PLAY_JSON_KEY', r'D:/Keys/play-service-account.json'))
    parser.add_argument('--src', type=Path, default=DEFAULT_SRC, help='prepared listing folder')
    parser.add_argument('--from', dest='source_backup', type=Path, help='restore/video: backup folder to take from')
    parser.add_argument('--backup-root', type=Path, default=DEFAULT_BACKUPS)
    parser.add_argument('--langs', help='comma-separated subset of languages')
    parser.add_argument('--texts-only', action='store_true')
    parser.add_argument('--yes', action='store_true', help='apply/restore/video: really commit to Google Play')
    args = parser.parse_args()

    src = args.source_backup if args.command in ('restore', 'video') else args.src
    if args.command in ('plan', 'apply', 'restore', 'video'):
        if not src or not src.is_dir():
            print('source folder not found: %s' % src)
            return 1
        langs = sorted(p.name for p in src.iterdir() if p.is_dir())
        if args.langs:
            langs = [l for l in langs if l in args.langs.split(',')]
        problems = [] if args.command in ('restore', 'video') else \
            [p for lang in langs for p in problems_of(lang, *read_local(src, lang))]
        if problems:
            print('PROBLEMS:\n - ' + '\n - '.join(problems))
            return 1
    if not Path(args.key).exists():
        print('service account key not found: pass --key')
        return 2

    play = Play(args.key, args.package)
    edit = None
    try:
        edit = play.call('POST', '/edits', body={})['id']
        if args.command == 'backup':
            do_backup(play, edit, args.backup_root)
            return 0
        remote = remote_state(play, edit)
        missing = [l for l in langs if l not in remote]
        if missing:
            print('WARNING: languages not in Play yet (will be created): ' + ', '.join(missing))
        live = args.command in ('apply', 'restore', 'video') and args.yes
        if args.command in ('apply', 'video') and live:
            do_backup(play, edit, args.backup_root)
        if args.command == 'video':
            videos = {l: v for l, v in saved_videos(src).items() if l in langs}
            if not videos:
                print('no video links in %s' % src)
                return 1
            stage_videos(play, edit, videos, remote, dry=not live)
        else:
            stage(play, edit, src, langs, args.texts_only, remote, dry=not live)
        if not live:
            print('\ndry run: nothing committed.' + ('' if args.command == 'plan' else ' Add --yes to publish.'))
            return 0
        commit(play, edit)
        edit = None
        print('committed')
        return 0
    except PlayError as error:
        print('\nERROR: %s' % error)
        return 3
    finally:
        if edit:
            try:
                play.call('DELETE', '/edits/%s' % edit)
            except PlayError:
                pass


if __name__ == '__main__':
    sys.exit(main())
