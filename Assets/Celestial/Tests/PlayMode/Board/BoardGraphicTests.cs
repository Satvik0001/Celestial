using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Celestial.Tests
{
    public sealed class BoardGraphicTests
    {
        private GameObject root;
        private BoardGraphic graphic;

        private BoardState Setup()
        {
            root = new GameObject("Board test canvas", typeof(Canvas));
            var child = new GameObject("Board", typeof(RectTransform), typeof(CanvasRenderer), typeof(BoardGraphic));
            child.transform.SetParent(root.transform, false);
            graphic = child.GetComponent<BoardGraphic>();
            graphic.rectTransform.sizeDelta = new Vector2(400, 500);
            var level = new LevelData
            {
                width = 5, height = 5,
                arrows = new List<ArrowData>
                {
                    new() { id = 1, direction = Direction.Right, cells = new() { new Cell(0, 1), new Cell(1, 1) } },
                    new() { id = 2, direction = Direction.Up, cells = new() { new Cell(3, 0), new Cell(3, 1) } }
                }
            };
            var board = new BoardState(level);
            graphic.SetBoard(board);
            return board;
        }

        [TearDown]
        public void Cleanup()
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        [Test]
        public void NearestArrowRemainsCorrectAfterResize()
        {
            Setup();
            Assert.AreEqual(1, graphic.HitTest(graphic.CellToLocal(new Cell(1, 1))));
            Assert.AreEqual(2, graphic.HitTest(graphic.CellToLocal(new Cell(3, 1))));
            Assert.AreEqual(0, graphic.HitTest(graphic.CellToLocal(new Cell(4, 4))));
            graphic.rectTransform.sizeDelta = new Vector2(230, 680);
            Assert.AreEqual(2, graphic.HitTest(graphic.CellToLocal(new Cell(3, 0))));
        }

        [UnityTest]
        public IEnumerator FlyingArrowIgnoresDuplicateTapsAndPauseStopsFlight()
        {
            var board = Setup();
            graphic.ReducedMotion = true;
            var cues = new List<BoardCue>();
            graphic.Cue += cues.Add;
            int completions = 0;
            var result = board.TryMove(2);
            Assert.IsTrue(result.Success);
            graphic.PlayMove(result, board, () => completions++);
            graphic.Paused = true;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.IsTrue(graphic.IsAnimating);
            Assert.AreEqual(0, graphic.HitTest(graphic.CellToLocal(new Cell(3, 1))));
            Assert.AreEqual(1, graphic.HitTest(graphic.CellToLocal(new Cell(1, 1))));
            Assert.AreEqual(0, completions);
            graphic.Paused = false;
            yield return new WaitForSecondsRealtime(.30f);
            Assert.IsFalse(graphic.IsAnimating);
            Assert.AreEqual(1, completions);
            Assert.AreEqual(0, graphic.HitTest(graphic.CellToLocal(new Cell(3, 1))));
            CollectionAssert.AreEqual(new[] { BoardCue.Selection, BoardCue.Release, BoardCue.Transform, BoardCue.Complete }, cues);
        }

        [UnityTest]
        public IEnumerator BlockedMoveDoesNotEmitSuccessfulCues()
        {
            var board = Setup();
            graphic.ReducedMotion = true;
            var cues = new List<BoardCue>();
            graphic.Cue += cues.Add;
            var result = board.TryMove(1);
            Assert.IsFalse(result.Success);
            int completions = 0;
            graphic.PlayBlocked(1, result, () => completions++);
            yield return new WaitForSecondsRealtime(.35f);
            Assert.AreEqual(1, completions);
            Assert.AreEqual(2, board.RemainingCount);
            CollectionAssert.AreEqual(new[] { BoardCue.Selection, BoardCue.Blocked }, cues);
        }
    }
}
