using System;
using Hauntscope.Gameplay.Config;
using Hauntscope.Gameplay.Environment;
using Hauntscope.Gameplay.Holiday;
using NUnit.Framework;

namespace Hauntscope.Tests.EditMode
{
    public sealed class HolidayTests
    {
        [Test]
        public void IsRunning_InsideDefaultDates_IsTrueWithoutConsole()
        {
            var holiday = new HolidayFixture();

            Assert.IsTrue(holiday.Event.IsRunning);
        }

        [Test]
        public void IsRunning_DayBeforeStart_IsFalse()
        {
            var holiday = new HolidayFixture();

            holiday.Clock.Today = new DateTime(2026, 12, 14);

            Assert.IsFalse(holiday.Event.IsRunning);
        }

        [Test]
        public void IsRunning_DayAfterEnd_IsFalse()
        {
            var holiday = new HolidayFixture();

            holiday.Clock.Today = new DateTime(2027, 1, 15);

            Assert.IsFalse(holiday.Event.IsRunning);
        }

        [Test]
        public void IsRunning_ConsoleSwitchedOff_IsFalse()
        {
            var holiday = new HolidayFixture();

            holiday.Remote.Values[RemoteKeys.XmasEnabled] = "false";

            Assert.IsFalse(holiday.Event.IsRunning);
        }

        [Test]
        public void IsRunning_ConsoleMovedEnd_FollowsConsole()
        {
            var holiday = new HolidayFixture();
            holiday.Remote.Values[RemoteKeys.XmasEnd] = "2027-01-20";

            holiday.Clock.Today = new DateTime(2027, 1, 18);

            Assert.IsTrue(holiday.Event.IsRunning);
        }

        [Test]
        public void Day_ThirdDay_IsThree()
        {
            var holiday = new HolidayFixture();

            holiday.Clock.Today = new DateTime(2026, 12, 17);

            Assert.AreEqual(3, holiday.Event.Day);
            Assert.AreEqual(31, holiday.Event.TotalDays);
        }

        [Test]
        public void Join_FirstTime_GivesWelcomeLuresOnce()
        {
            var holiday = new HolidayFixture();
            string source = null;
            holiday.Collection.Joined += s => source = s;

            holiday.Collection.Join("menu");
            holiday.Collection.Join("menu");

            Assert.AreEqual("menu", source);
            Assert.AreEqual(holiday.Config.WelcomeLures, holiday.Collection.LureCount(holiday.Config.WelcomeLureId));
        }

        [Test]
        public void StateOf_TodayAndYesterday_AreClaimable()
        {
            var holiday = new HolidayFixture();
            holiday.Clock.Today = new DateTime(2026, 12, 18);
            var calendar = holiday.Collection.Calendar;

            Assert.AreEqual(AdventDayState.Claimable, calendar.StateOf(4));
            Assert.AreEqual(AdventDayState.Claimable, calendar.StateOf(3));
            Assert.AreEqual(AdventDayState.Missed, calendar.StateOf(2));
            Assert.AreEqual(AdventDayState.Locked, calendar.StateOf(5));
        }

        [Test]
        public void ClaimAdvent_EctoplasmDay_PaysAndCannotRepeat()
        {
            var holiday = new HolidayFixture();

            var first = holiday.Collection.ClaimAdvent(1);
            var second = holiday.Collection.ClaimAdvent(1);

            Assert.AreEqual(HolidayFixture.AdventEcto, first.Ectoplasm);
            Assert.IsNull(second);
            Assert.AreEqual(HolidayFixture.AdventEcto, holiday.Store.Progress.Ectoplasm.Value);
            Assert.AreEqual(AdventDayState.Claimed, holiday.Collection.Calendar.StateOf(1));
        }

        [Test]
        public void ClaimAdvent_LureDay_AddsLures()
        {
            var holiday = new HolidayFixture();
            holiday.Clock.Today = new DateTime(2026, 12, 16);

            holiday.Collection.ClaimAdvent(2);

            Assert.AreEqual(2, holiday.Collection.LureCount(HolidayFixture.TreeId));
        }

        [Test]
        public void ClaimAdvent_VisitorDay_InvitesGhostToNextHunt()
        {
            var holiday = new HolidayFixture();
            holiday.Clock.Today = new DateTime(2026, 12, 17);

            holiday.Collection.ClaimAdvent(3);

            Assert.AreSame(holiday.Poltergeist, holiday.Picker.Pick(5));
            Assert.AreEqual(string.Empty, holiday.Collection.PendingInvite);
        }

        [Test]
        public void ClaimAdvent_SevenDaysInARow_EarnsStarOnce()
        {
            var holiday = new HolidayFixture();
            AdventClaim last = null;

            for (var day = 1; day <= 7; day++)
            {
                holiday.Clock.Today = new DateTime(2026, 12, 14 + day);
                last = holiday.Collection.ClaimAdvent(day);
            }

            Assert.IsTrue(last.StarEarned);
            Assert.AreEqual(7, last.Streak);
            Assert.AreEqual(HolidayFixture.StarId, holiday.Collection.PendingInvite);
        }

        [Test]
        public void ClaimAdvent_YesterdayLate_KeepsStreak()
        {
            var holiday = new HolidayFixture();
            holiday.Collection.ClaimAdvent(1);
            holiday.Clock.Today = new DateTime(2026, 12, 17);

            holiday.Collection.ClaimAdvent(2);
            var claim = holiday.Collection.ClaimAdvent(3);

            Assert.AreEqual(3, claim.Streak);
        }

        [Test]
        public void ClaimAdvent_MissedDay_BreaksStreak()
        {
            var holiday = new HolidayFixture();
            holiday.Collection.ClaimAdvent(1);
            holiday.Clock.Today = new DateTime(2026, 12, 18);

            var claim = holiday.Collection.ClaimAdvent(4);

            Assert.AreEqual(1, claim.Streak);
            Assert.IsFalse(claim.StarEarned);
        }

        [Test]
        public void BuyLure_EnoughEctoplasm_SpendsAndAdds()
        {
            var holiday = new HolidayFixture(ectoplasm: 100);

            var result = holiday.Collection.BuyLure(holiday.Tree);

            Assert.AreEqual(HolidayPurchase.Bought, result);
            Assert.AreEqual(1, holiday.Collection.LureCount(HolidayFixture.TreeId));
            Assert.AreEqual(100 - HolidayFixture.TreePrice, holiday.Store.Progress.Ectoplasm.Value);
        }

        [Test]
        public void BuyLure_NotEnoughEctoplasm_Refuses()
        {
            var holiday = new HolidayFixture(ectoplasm: 10);

            var result = holiday.Collection.BuyLure(holiday.Tree);

            Assert.AreEqual(HolidayPurchase.NotEnoughEctoplasm, result);
            Assert.AreEqual(0, holiday.Collection.LureCount(HolidayFixture.TreeId));
        }

        [Test]
        public void GrantAdLure_TwiceSameDay_GivesOne()
        {
            var holiday = new HolidayFixture();

            holiday.Collection.GrantAdLure(holiday.Tree);
            holiday.Collection.GrantAdLure(holiday.Tree);

            Assert.AreEqual(1, holiday.Collection.LureCount(HolidayFixture.TreeId));
            Assert.IsFalse(holiday.Collection.CanTakeAdLure);
        }

        [Test]
        public void PlaceLure_Owned_SpendsOneAndReports()
        {
            var holiday = new HolidayFixture();
            holiday.Collection.GrantAdLure(holiday.Tree);
            string placed = null;
            holiday.Collection.LurePlaced += id => placed = id;

            var ok = holiday.Collection.PlaceLure(HolidayFixture.TreeId);

            Assert.IsTrue(ok);
            Assert.AreEqual(HolidayFixture.TreeId, placed);
            Assert.AreEqual(0, holiday.Collection.TotalLures);
        }

        [Test]
        public void OpenGift_HighRoll_PaysEctoplasm()
        {
            var holiday = new HolidayFixture();
            holiday.Random.Enqueue(0f, 0.99f);

            var gift = holiday.Collection.OpenGift();

            Assert.IsFalse(gift.IsLure);
            Assert.AreEqual(holiday.Config.GiftEctoplasm, holiday.Store.Progress.Ectoplasm.Value);
        }

        [Test]
        public void OpenGift_LowRoll_GivesLure()
        {
            var holiday = new HolidayFixture();
            holiday.Random.Enqueue(0f, 0f);

            var gift = holiday.Collection.OpenGift();

            Assert.IsTrue(gift.IsLure);
            Assert.AreEqual(1, holiday.Collection.TotalLures);
        }

        [Test]
        public void Owns_FreeFilter_WhileRunning()
        {
            var holiday = new HolidayFixture();

            Assert.IsTrue(holiday.Collection.Owns(holiday.Frost));
            Assert.IsFalse(holiday.Collection.Owns(holiday.Garland));
        }

        [Test]
        public void BuySkin_HudSkin_SpendsAndWears()
        {
            var holiday = new HolidayFixture(ectoplasm: 500);

            var result = holiday.Collection.BuySkin(holiday.Garland);

            Assert.AreEqual(HolidayPurchase.Bought, result);
            Assert.AreSame(holiday.Garland, holiday.Collection.WornIn(HolidaySkinSlot.Hud));
        }

        [Test]
        public void Toggle_FreeFilter_WearsThenTakesOff()
        {
            var holiday = new HolidayFixture();

            holiday.Collection.Toggle(holiday.Frost);
            var worn = holiday.Collection.WornIn(HolidaySkinSlot.Filter);
            holiday.Collection.Toggle(holiday.Frost);

            Assert.AreSame(holiday.Frost, worn);
            Assert.IsNull(holiday.Collection.WornIn(HolidaySkinSlot.Filter));
        }

        [Test]
        public void GrantBundle_Once_UnlocksHudSkinsLuresAndEctoplasm()
        {
            var holiday = new HolidayFixture();

            holiday.Collection.GrantBundle();
            holiday.Collection.GrantBundle();

            Assert.IsTrue(holiday.Collection.Owns(holiday.Garland));
            Assert.AreEqual(holiday.Config.BundleLuresEach, holiday.Collection.LureCount(HolidayFixture.GiftId));
            Assert.AreEqual(holiday.Config.BundleEctoplasm, holiday.Store.Progress.Ectoplasm.Value);
        }

        [Test]
        public void RecordCapture_WinterGhosts_CountTowardHost()
        {
            var holiday = new HolidayFixture(goal: 2);

            holiday.Collection.RecordCapture(holiday.Wisp);
            holiday.Collection.RecordCapture(holiday.Plain);
            holiday.Collection.RecordCapture(holiday.Poltergeist);

            Assert.AreEqual(2, holiday.Collection.WinterCatches);
            Assert.IsTrue(holiday.Collection.IsHostCalled);
        }

        [Test]
        public void RecordCapture_Host_AwardsTrophy()
        {
            var holiday = new HolidayFixture();

            holiday.Collection.RecordCapture(holiday.Host);

            Assert.IsTrue(holiday.Collection.HasTrophy);
            Assert.IsFalse(holiday.Collection.IsHostCalled);
        }

        [Test]
        public void Reload_AfterProgress_KeepsEverything()
        {
            var holiday = new HolidayFixture(ectoplasm: 1000);
            holiday.Collection.Join("menu");
            holiday.Collection.ClaimAdvent(1);
            holiday.Collection.BuySkin(holiday.Garland);
            holiday.Collection.RecordCapture(holiday.Wisp);

            var reloaded = holiday.Reload();

            Assert.IsTrue(reloaded.IsJoined);
            Assert.AreEqual(AdventDayState.Claimed, reloaded.Calendar.StateOf(1));
            Assert.AreSame(holiday.Garland, reloaded.WornIn(HolidaySkinSlot.Hud));
            Assert.AreEqual(1, reloaded.WinterCatches);
            Assert.IsTrue(reloaded.HasCaught(HolidayFixture.WispId));
        }

        [Test]
        public void Pick_EventOver_ReturnsNull()
        {
            var holiday = new HolidayFixture();
            holiday.Clock.Today = new DateTime(2027, 2, 1);

            Assert.IsNull(holiday.Picker.Pick(5));
        }

        [Test]
        public void Pick_FestiveRoom_PrefersUncaughtKind()
        {
            var holiday = new HolidayFixture();
            holiday.GoFestive();
            holiday.Collection.RecordCapture(holiday.Wisp);

            var ghost = holiday.Picker.Pick(5);

            Assert.AreSame(holiday.Poltergeist, ghost);
        }

        [Test]
        public void Pick_FestiveRoomGoalMet_BringsHost()
        {
            var holiday = new HolidayFixture(goal: 1);
            holiday.GoFestive();
            holiday.Collection.RecordCapture(holiday.Wisp);

            Assert.AreSame(holiday.Host, holiday.Picker.Pick(5));
        }

        [Test]
        public void Pick_OrdinaryHuntHighRoll_ReturnsNull()
        {
            var holiday = new HolidayFixture();
            holiday.Random.Enqueue(0.99f);

            Assert.IsNull(holiday.Picker.Pick(5));
        }

        [Test]
        public void Pick_OrdinaryHuntLowRoll_NeverHost()
        {
            var holiday = new HolidayFixture(goal: 1);
            holiday.Collection.RecordCapture(holiday.Wisp);
            holiday.Random.Enqueue(0f, 0f);

            var ghost = holiday.Picker.Pick(5);

            Assert.AreSame(holiday.Poltergeist, ghost);
        }

        [Test]
        public void Pick_FirstHunt_ReturnsNull()
        {
            var holiday = new HolidayFixture();
            holiday.Random.Enqueue(0f);

            Assert.IsNull(holiday.Picker.Pick(1));
        }

        [Test]
        public void Launch_FestiveRoomInAr_IsNotFestive()
        {
            var holiday = new HolidayFixture();
            holiday.Launch.SelectRoom(VirtualRoomId.FestiveParlor);

            holiday.Launch.Select(HuntEnvironment.Ar);

            Assert.IsFalse(holiday.Launch.IsFestive);
        }
    }
}
