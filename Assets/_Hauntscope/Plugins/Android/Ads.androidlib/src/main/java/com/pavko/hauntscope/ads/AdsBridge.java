package com.pavko.hauntscope.ads;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.telephony.TelephonyManager;

import com.google.ads.mediation.admob.AdMobAdapter;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.FormError;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;

import java.util.Arrays;
import java.util.HashSet;
import java.util.Locale;
import java.util.Set;
import java.util.TimeZone;
import java.util.concurrent.atomic.AtomicBoolean;

/**
 * The only native code of Hauntscope ads: Google UMP consent, the Mobile Ads SDK, and one rewarded and one
 * interstitial ad kept loaded. Unity drives it through JNI (AdMobAdsService); every callback is reported as a
 * named event, because the SDK's callbacks are abstract classes an AndroidJavaProxy cannot implement.
 *
 * When UMP does not answer (an error or no reply within the timeout; 99 of 700 starts in 28 days, mostly Mexico, the US
 * and Asia) ads still start where no consent is needed: outside the EEA, the UK and Switzerland, and only as
 * non-personalised requests. Where consent is or may be needed the game waits for UMP, so GDPR is never bypassed.
 */
public final class AdsBridge {
    public interface Listener {
        void onEvent(String name, String detail);
    }

    private final Activity activity;
    private final String rewardedUnitId;
    private final String interstitialUnitId;
    private final Listener listener;
    private final AtomicBoolean sdkStarted = new AtomicBoolean(false);
    private final Handler handler = new Handler(Looper.getMainLooper());

    // EEA, the UK and Switzerland: personal data needs consent there, so no ads without UMP's answer.
    private static final Set<String> CONSENT_COUNTRIES = new HashSet<>(Arrays.asList(
            "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE", "IT", "LV", "LT", "LU", "MT",
            "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE", "IS", "LI", "NO", "GB", "UK", "CH", "GI", "GG", "JE", "IM", "AX",
            "GF", "GP", "MQ", "YT", "RE", "MF"));
    // European time zones outside that area; any other Europe/ zone counts as a consent region.
    private static final Set<String> OTHER_EUROPE_ZONES = new HashSet<>(Arrays.asList(
            "Europe/Kyiv", "Europe/Kiev", "Europe/Uzhgorod", "Europe/Zaporozhye", "Europe/Simferopol", "Europe/Moscow",
            "Europe/Minsk", "Europe/Istanbul", "Europe/Volgograd", "Europe/Kirov", "Europe/Samara", "Europe/Ulyanovsk",
            "Europe/Saratov", "Europe/Astrakhan", "Europe/Kaliningrad", "Europe/Chisinau", "Europe/Tiraspol",
            "Europe/Belgrade", "Europe/Sarajevo", "Europe/Skopje", "Europe/Podgorica", "Europe/Tirane"));
    private static final String[] CONSENT_ZONES = {
            "Atlantic/Canary", "Atlantic/Madeira", "Atlantic/Azores", "Atlantic/Reykjavik", "Atlantic/Faroe", "Arctic/Longyearbyen"};

    private ConsentInformation consent;
    private RewardedAd rewarded;
    private InterstitialAd interstitial;
    private boolean loadingRewarded;
    private boolean loadingInterstitial;
    private long consentTimeoutMs;
    // UMP answered on this run; until then a retry asks again, even while non-personalised ads already run.
    private volatile boolean consentResolved;
    // Ads started without UMP's answer: requests are non-personalised until UMP allows more.
    private volatile boolean limitedAds;

    public AdsBridge(Activity activity, String rewardedUnitId, String interstitialUnitId, Listener listener) {
        this.activity = activity;
        this.rewardedUnitId = rewardedUnitId;
        this.interstitialUnitId = interstitialUnitId;
        this.listener = listener;
    }

    /** Consent first (a form only where the law requires one), then the SDK; no answer within the timeout counts as a failure. */
    public void initialize(long consentTimeoutMs) {
        this.consentTimeoutMs = consentTimeoutMs;
        requestConsent();
    }

    /**
     * Asks UMP again after a failed request (no network on a fresh install). Unity calls it with a pause and when the
     * game comes back to the foreground; once the SDK runs it does nothing.
     */
    public void retryConsent() {
        if (!consentResolved)
            requestConsent();
    }

    private void requestConsent() {
        activity.runOnUiThread(() -> {
            if (consent == null)
                consent = UserMessagingPlatform.getConsentInformation(activity);
            AtomicBoolean settled = new AtomicBoolean(false);
            if (consentTimeoutMs > 0)
                handler.postDelayed(() -> {
                    if (settled.compareAndSet(false, true))
                        onConsentUnavailable("timeout");
                }, consentTimeoutMs);
            ConsentRequestParameters parameters = new ConsentRequestParameters.Builder().build();
            // A late answer after the timeout is still taken: it can only lift the limits.
            consent.requestConsentInfoUpdate(activity, parameters,
                    () -> {
                        settled.set(true);
                        consentResolved = true;
                        UserMessagingPlatform.loadAndShowConsentFormIfRequired(activity, this::onConsentAnswered);
                    },
                    requestError -> {
                        if (settled.compareAndSet(false, true))
                            onConsentUnavailable("request_" + requestError.getErrorCode());
                    });
        });
    }

    private void onConsentAnswered(FormError formError) {
        if (formError != null)
            listener.onEvent("consent_error", "form_" + formError.getErrorCode());
        if (consent.canRequestAds()) {
            limitedAds = false;
            startAds("ok");
        } else if (formError != null) {
            startWithoutConsent();
        } else {
            limitedAds = false;
            listener.onEvent("init", "no_consent");
        }
    }

    // A consent given on an earlier run still counts; without one, ads start only where none is needed.
    private void onConsentUnavailable(String reason) {
        listener.onEvent("consent_error", reason);
        if (consent.canRequestAds())
            startAds("ok");
        else
            startWithoutConsent();
    }

    private void startWithoutConsent() {
        if (needsConsent()) {
            listener.onEvent("init", "error");
            return;
        }

        limitedAds = true;
        startAds("limited");
    }

    // Unsure means yes: UMP's own word, a GDPR flag stored by an earlier run, or any hint of a consent country in the
    // SIM, the mobile network, the locale or the time zone.
    private boolean needsConsent() {
        if (consent.getConsentStatus() == ConsentInformation.ConsentStatus.REQUIRED)
            return true;

        try {
            SharedPreferences preferences = activity.getSharedPreferences(activity.getPackageName() + "_preferences", Context.MODE_PRIVATE);
            if (preferences.getInt("IABTCF_gdprApplies", 0) == 1)
                return true;
        } catch (ClassCastException ignored) {
            return true;
        }

        TelephonyManager telephony = (TelephonyManager) activity.getSystemService(Context.TELEPHONY_SERVICE);
        if (telephony != null && (isConsentCountry(telephony.getSimCountryIso()) || isConsentCountry(telephony.getNetworkCountryIso())))
            return true;

        if (isConsentCountry(Locale.getDefault().getCountry()))
            return true;

        String zone = TimeZone.getDefault().getID();
        if (zone.startsWith("Europe/") && !OTHER_EUROPE_ZONES.contains(zone))
            return true;
        for (String consentZone : CONSENT_ZONES)
            if (consentZone.equals(zone))
                return true;
        return false;
    }

    private static boolean isConsentCountry(String country) {
        return country != null && CONSENT_COUNTRIES.contains(country.toUpperCase(Locale.ROOT));
    }

    private boolean canRequest() {
        return limitedAds || (consent != null && consent.canRequestAds());
    }

    private AdRequest request() {
        AdRequest.Builder builder = new AdRequest.Builder();
        if (limitedAds) {
            Bundle extras = new Bundle();
            extras.putString("npa", "1");
            builder.addNetworkExtrasBundle(AdMobAdapter.class, extras);
        }
        return builder.build();
    }

    public boolean isPrivacyOptionsRequired() {
        return consent != null
                && consent.getPrivacyOptionsRequirementStatus() == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
    }

    public void showPrivacyOptions() {
        activity.runOnUiThread(() -> UserMessagingPlatform.showPrivacyOptionsForm(activity,
                formError -> listener.onEvent("privacy_closed", formError != null ? formError.getMessage() : "")));
    }

    public void loadRewarded() {
        activity.runOnUiThread(() -> {
            if (rewarded != null || loadingRewarded || !sdkStarted.get() || !canRequest())
                return;

            loadingRewarded = true;
            RewardedAd.load(activity, rewardedUnitId, request(), new RewardedAdLoadCallback() {
                @Override
                public void onAdLoaded(RewardedAd ad) {
                    loadingRewarded = false;
                    rewarded = ad;
                    listener.onEvent("rewarded_loaded", "");
                }

                @Override
                public void onAdFailedToLoad(LoadAdError error) {
                    loadingRewarded = false;
                    listener.onEvent("rewarded_failed", error.getMessage());
                }
            });
        });
    }

    public void loadInterstitial() {
        activity.runOnUiThread(() -> {
            if (interstitial != null || loadingInterstitial || !sdkStarted.get() || !canRequest())
                return;

            loadingInterstitial = true;
            InterstitialAd.load(activity, interstitialUnitId, request(), new InterstitialAdLoadCallback() {
                @Override
                public void onAdLoaded(InterstitialAd ad) {
                    loadingInterstitial = false;
                    interstitial = ad;
                    listener.onEvent("interstitial_loaded", "");
                }

                @Override
                public void onAdFailedToLoad(LoadAdError error) {
                    loadingInterstitial = false;
                    listener.onEvent("interstitial_failed", error.getMessage());
                }
            });
        });
    }

    /** Reports "rewarded_closed" with "earned" when the reward was granted before the ad was closed. */
    public void showRewarded() {
        activity.runOnUiThread(() -> {
            RewardedAd ad = rewarded;
            rewarded = null;
            if (ad == null) {
                listener.onEvent("rewarded_closed", "show_failed");
                return;
            }

            AtomicBoolean earned = new AtomicBoolean(false);
            ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                @Override
                public void onAdDismissedFullScreenContent() {
                    listener.onEvent("rewarded_closed", earned.get() ? "earned" : "");
                    loadRewarded();
                }

                @Override
                public void onAdFailedToShowFullScreenContent(AdError error) {
                    listener.onEvent("rewarded_closed", "show_failed");
                    loadRewarded();
                }
            });
            ad.show(activity, rewardItem -> earned.set(true));
        });
    }

    public void showInterstitial() {
        activity.runOnUiThread(() -> {
            InterstitialAd ad = interstitial;
            interstitial = null;
            if (ad == null) {
                listener.onEvent("interstitial_closed", "show_failed");
                return;
            }

            ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                @Override
                public void onAdDismissedFullScreenContent() {
                    listener.onEvent("interstitial_closed", "");
                    loadInterstitial();
                }

                @Override
                public void onAdFailedToShowFullScreenContent(AdError error) {
                    listener.onEvent("interstitial_closed", "show_failed");
                    loadInterstitial();
                }
            });
            ad.show(activity);
        });
    }

    /**
     * Reports "init" as "ok", "limited" (started without UMP's answer, non-personalised), "no_consent" (the player's
     * answer) or "error" (UMP failed where consent may be needed, worth a retry). Starting twice only reports again.
     */
    private void startAds(String result) {
        if (!sdkStarted.compareAndSet(false, true)) {
            listener.onEvent("init", result);
            loadRewarded();
            loadInterstitial();
            return;
        }

        // Initialisation does disk and network work, so it runs off the UI thread, as Google recommends.
        new Thread(() -> MobileAds.initialize(activity, status -> activity.runOnUiThread(() -> {
            listener.onEvent("init", result);
            loadRewarded();
            loadInterstitial();
        }))).start();
    }
}
