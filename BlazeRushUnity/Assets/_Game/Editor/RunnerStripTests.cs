using System;
using BlazeRush.Core;
using BlazeRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class RunnerStripTests
    {
        [Test]
        public void EveryRunnerHasThreeDistinctPreloadedComboImpacts()
        {
            var clips=new System.Collections.Generic.HashSet<AudioClip>();
            for(int i=0;i<RunnerRoster.Count;i++)
            {
                var entry=RunnerRoster.At(i);
                for(int step=1;step<=3;step++)
                {
                    var clip=entry.LoadCombo(step);
                    Assert.IsNotNull(clip,$"{entry.Id} step {step}");
                    Assert.IsTrue(clips.Add(clip),clip.name);
                    Assert.IsTrue(clip.preloadAudioData,clip.name);
                    Assert.AreEqual(AudioClipLoadType.DecompressOnLoad,clip.loadType);
                    Assert.AreEqual(1,clip.channels);
                    Assert.That(clip.length,Is.InRange(.1f,.4f));
                    var pcm=new float[clip.samples];
                    Assert.IsTrue(clip.GetData(pcm,0),clip.name);
                    Assert.Less(Mathf.Abs(pcm[0]),.001f);
                    Assert.Less(Mathf.Abs(pcm[pcm.Length-1]),.001f);
                    float peak=0;
                    foreach(float sample in pcm) peak=Mathf.Max(peak,Mathf.Abs(sample));
                    Assert.That(peak,Is.InRange(.35f,.9f),clip.name);
                }
            }
        }

        [Test]
        public void EverySavedIdHasOneLocalizedCardAndModel()
        {
            Assert.AreEqual(Enum.GetValues(typeof(RunnerId)).Length,RunnerRoster.Count);
            for(int i=0;i<RunnerRoster.Count;i++)
            {
                var card=RunnerRoster.At(i);
                Assert.AreEqual(i,RunnerRoster.IndexOf(card.Id));
                Assert.IsNotNull(Resources.Load<Texture2D>("Panels/"+card.Portrait));
                Assert.IsNotNull(Resources.Load<GameObject>(card.Prefab));
                foreach(var locale in PanelText.SupportedLocales)
                {
                    var (name,title)=card.Labels(PanelText.Load(locale));
                    Assert.IsNotEmpty(name,locale);
                    Assert.IsNotEmpty(title,locale);
                }
            }
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        [TestCase(12)]
        [TestCase(100)]
        public void OpeningRevealsAnySelectionAndOnlyDrawsVisibleCards(int count)
        {
            var row=new RunnerStrip(count);
            for(int i=0;i<count;i++)
            {
                row.Focus(i);
                Assert.That(row.Left(i),Is.InRange(0f,RunnerStrip.Width-RunnerStrip.Card));
                Assert.That(i,Is.InRange(row.First,row.End-1));
                Assert.LessOrEqual(row.End-row.First,5);
                var p=new Vector2(row.Left(i)+20,30);
                row.Begin(p);
                Assert.AreEqual(i,row.Move(p+Vector2.right*3,.016f,true));
            }
            Assert.AreEqual(row.Limit,row.Offset);
            row.Scroll(-100000);
            Assert.AreEqual(0,row.Offset);
        }

        [Test]
        public void DragDoesNotSelectEvenAfterReturningToSameCard()
        {
            var row=new RunnerStrip(10);
            var p=new Vector2(135,25);
            row.Begin(p);
            row.Move(p-Vector2.right*26,.02f,false);
            Assert.AreEqual(26,row.Offset);
            Assert.AreEqual(-1,row.Move(p,.02f,true));
            Assert.AreEqual(0,row.Offset);
            row.Begin(p);
            Assert.AreEqual(-1,row.Move(p+Vector2.up*18,.02f,true));
            row.Begin(p);
            row.Cancel();
            Assert.AreEqual(-1,row.Move(p,.02f,true));
        }

        [Test]
        public void SwipeCoastsContinuouslyAndStopsAtBounds()
        {
            var row=new RunnerStrip(14);
            var start=new Vector2(230,60);
            row.Begin(start);
            var end=start-Vector2.right*37;
            row.Move(end,.033f,false);
            Assert.AreEqual(-1,row.Move(end,.016f,true));
            row.Tick(.016f);
            Assert.Greater(row.Offset,37);
            Assert.Less(row.Offset,RunnerStrip.Step);
            row.Begin(start);
            Assert.AreEqual(-1,row.Pressed);
            float stopped=row.Offset;
            row.Tick(.05f);
            Assert.AreEqual(stopped,row.Offset);
            Assert.AreEqual(-1,row.Move(new Vector2(-2000,50),.016f,true));
            row.Tick(.05f);
            Assert.AreEqual(row.Limit,row.Offset);
        }

        [Test]
        public void GapAndClippedReleaseDoNotPickAdjacentCards()
        {
            var row=new RunnerStrip(5);
            var gap=new Vector2(RunnerStrip.Card+2,30);
            row.Begin(gap);
            Assert.AreEqual(-1,row.Move(gap,.016f,true));
            var edge=new Vector2(RunnerStrip.Width-1,30);
            row.Begin(edge);
            Assert.AreEqual(-1,row.Move(edge+Vector2.right*2,.016f,true));
            row.Begin(edge);
            Assert.AreEqual(3,row.Move(edge,.016f,true));
        }
    }
}
