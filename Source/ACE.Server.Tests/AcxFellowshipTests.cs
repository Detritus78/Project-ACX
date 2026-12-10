using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Entity;
using ACE.Server.Managers;

namespace ACE.Server.Tests
{
    /// <summary>
    /// Project ACX (2026-12-10): the pure rules behind mixed-level fellowships and the catch-up bonus
    /// </summary>
    [TestClass]
    public class AcxFellowshipTests
    {
        [TestMethod]
        public void A_fellow_shares_a_monster_within_the_gap_above_them()
        {
            Assert.IsTrue(Fellowship.AcxCanFight(70, 75, 15));     // a 70 in a level 75 dungeon
            Assert.IsTrue(Fellowship.AcxCanFight(70, 85, 15));     // the edge
            Assert.IsFalse(Fellowship.AcxCanFight(70, 86, 15));
            Assert.IsFalse(Fellowship.AcxCanFight(70, 130, 15));   // the veteran's zone
            Assert.IsTrue(Fellowship.AcxCanFight(105, 75, 15));    // a veteran can always fight what's below
            Assert.IsFalse(Fellowship.AcxCanFight(105, 75, -1));   // -1 turns the rule off
        }

        [TestMethod]
        public void The_share_goes_by_how_many_share_the_kill()
        {
            Assert.AreEqual(1.0, Fellowship.AcxSharePercent(1));
            Assert.AreEqual(0.75, Fellowship.AcxSharePercent(2));
            Assert.AreEqual(0.6, Fellowship.AcxSharePercent(3));
        }

        [TestMethod]
        public void The_catch_up_bonus_fades_by_levels_behind_the_leaders()
        {
            Assert.AreEqual(1.0, AcxCatchUp.Fraction(20, 90, 30, 10));    // far behind: all of it
            Assert.AreEqual(1.0, AcxCatchUp.Fraction(60, 90, 30, 10));    // 30 behind
            Assert.AreEqual(0.5, AcxCatchUp.Fraction(70, 90, 30, 10));    // 20 behind: half
            Assert.AreEqual(0.0, AcxCatchUp.Fraction(80, 90, 30, 10));    // 10 behind: none
            Assert.AreEqual(0.0, AcxCatchUp.Fraction(101, 90, 30, 10));   // a leader
            Assert.AreEqual(0.0, AcxCatchUp.Fraction(50, 0, 30, 10));     // nobody to chase yet
        }
    }
}
