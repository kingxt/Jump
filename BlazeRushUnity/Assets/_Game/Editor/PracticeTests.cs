using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class PracticeTests
    {
        static BlazePhysicsEngine Start()
        {
            var game = new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            game.ResetPractice();
            return game;
        }

        static void WaitForGuide(BlazePhysicsEngine game, PracticeLesson expected)
        {
            for (int i=0; i<480 && !game.WaitingForStroke; i++) game.StepFixed();
            Assert.AreEqual(expected,game.Lesson);
            Assert.IsTrue(game.WaitingForStroke);
            Assert.IsFalse(game.OnCord || game.ActiveCord.IsActive);
            Assert.AreEqual(RunState.Playing,game.State);
        }

        static void Trace(BlazePhysicsEngine game, int direction=1)
        {
            var a=game.GuideCenter-game.GuideHalf*direction;
            var b=game.GuideCenter+game.GuideHalf*direction;
            // The rendered drag preview must not start the drop before release.
            game.SetOrUpdateCord(a,b);
            game.StepFixed();
            Assert.IsTrue(game.TryPracticeStroke(a,b));
            Assert.IsFalse(game.WaitingForStroke || game.TryPracticeStroke(a,b));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void SevenStrokesTeachOneEchoAndPlayTheWholeRush(int direction)
        {
            var game=Start();
            int echoes=0,perfects=0,wings=0;
            game.OnActionEvent+=(action,p,n)=>{
                if(action==RunnerActionEvent.BounceGood && game.Echo.Returning) echoes++;
                if(action==RunnerActionEvent.BouncePerfect) Assert.AreEqual(++perfects,n);
                if(action==RunnerActionEvent.JetWingTriggered) wings++;
            };
            foreach(var lesson in new[]{PracticeLesson.Catch, PracticeLesson.Short,
                PracticeLesson.Tilt, PracticeLesson.Echo})
            {
                WaitForGuide(game,lesson);
                Assert.AreEqual(0,game.RocketStack);
                Trace(game,direction);
            }
            for(int i=0;i<3;i++)
            {
                WaitForGuide(game,PracticeLesson.Perfect);
                Assert.AreEqual(1,echoes);
                Assert.AreEqual(i,game.RocketStack);
                Trace(game,direction);
            }
            for(int i=0;i<120 && !game.IsInvincibleRush;i++) game.StepFixed();
            Assert.AreEqual(PracticeLesson.Wings,game.Lesson);
            float start=game.ElapsedSec;
            int meters=game.PeakMeters;
            for(int i=0;i<360 && game.Lesson!=PracticeLesson.Complete;i++) game.StepFixed();
            Assert.AreEqual(PracticeLesson.Complete,game.Lesson);
            Assert.GreaterOrEqual(game.ElapsedSec-start,game.Consts.jetWingSupernovaDurationSec);
            Assert.Greater(game.PeakMeters-meters,370);
            Assert.AreEqual(3,perfects);
            Assert.AreEqual(1,wings);
            Assert.IsFalse(game.IsInvincibleRush || game.Guarded || game.WallRunning || game.Vortex.Active);
            Assert.IsEmpty(game.RockPlates);
            Assert.IsEmpty(game.Crystals);
            Assert.AreEqual(0,game.CrystalsCollected);
            Assert.AreEqual(RuneKind.None,game.TimedRune);
        }

        [Test]
        public void MissesRetryInPlaceAndSkippingRestoresRankedPhysics()
        {
            var game=Start();
            WaitForGuide(game,PracticeLesson.Catch);
            var start=game.PosU;
            var clock=game.ElapsedSec;
            for(int i=0;i<1200;i++) game.StepFixed();
            Assert.AreEqual(start,game.PosU);
            Assert.AreEqual(clock,game.ElapsedSec);
            Assert.IsFalse(game.TryPracticeStroke(start,start));
            Assert.IsFalse(game.TryPracticeStroke(start-Vector2.right*75,start+Vector2.right*75));
            Trace(game);
            WaitForGuide(game,PracticeLesson.Short);
            var c=game.GuideCenter;
            Assert.IsFalse(game.TryPracticeStroke(c-Vector2.right*90,c+Vector2.right*90));
            Trace(game);
            WaitForGuide(game,PracticeLesson.Tilt);
            c=game.GuideCenter;
            Assert.IsFalse(game.TryPracticeStroke(c-Vector2.right*60,c+Vector2.right*60));
            Trace(game);
            WaitForGuide(game,PracticeLesson.Echo);
            c=game.GuideCenter;
            var wrong=new Vector2(56,-16);
            game.SetOrUpdateCord(c-wrong,c+wrong);
            Assert.IsFalse(game.TryPracticeStroke(c-wrong,c+wrong));
            Assert.IsFalse(game.Echo.Active || game.ActiveCord.IsActive);
            Trace(game);
            WaitForGuide(game,PracticeLesson.Perfect);
            c=game.GuideCenter;
            Assert.IsFalse(game.TryPracticeStroke(c-Vector2.right*20,c+Vector2.right*80));
            game.ResetEndless();
            Assert.IsFalse(game.Practicing || game.WaitingForStroke || game.ActiveCord.IsActive);
            Assert.AreEqual(0,game.PeakMeters);
            Assert.AreEqual(4,game.RockPlates.Count);
            Assert.AreEqual(50,game.Crystals.Count);
            for(int i=0;i<300;i++) game.StepFixed();
            Assert.AreEqual(RunState.FellIntoLava,game.State);
        }
    }
}
