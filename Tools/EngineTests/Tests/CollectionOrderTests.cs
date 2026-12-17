using System.Collections.Generic;
using DLS.Description;
using NUnit.Framework;

namespace DLS.Tests
{
	// Dragging chips and starred items into new places in the editor's panel and bottom bar.
	public class CollectionOrderTests
	{
		static ProjectDescription Project()
		{
			return new ProjectDescription
			{
				StarredList = new List<StarredItem>
				{
					new("IN/OUT", true),
					new("NAND", false),
					new("CLOCK", false),
					new("BASIC", true)
				},
				ChipCollections = new List<ChipCollection>
				{
					new("BASIC", "AND", "NOT", "NAND", "TRI-STATE BUFFER"),
					new("IN/OUT", "IN-1", "OUT-1", "KEY"),
					new("OTHER", "ADDER")
				}
			};
		}

		static string Starred(ProjectDescription project) => string.Join(",", project.StarredList.ConvertAll(item => item.Name));
		static string Chips(ProjectDescription project, string collection) => string.Join(",", project.FindCollection(collection).Chips);

		[TestCase(0, 2, "NAND,IN/OUT,CLOCK,BASIC")]
		[TestCase(0, 4, "NAND,CLOCK,BASIC,IN/OUT")]
		[TestCase(3, 0, "BASIC,IN/OUT,NAND,CLOCK")]
		[TestCase(2, 1, "IN/OUT,CLOCK,NAND,BASIC")]
		public void StarredItemsMoveToTheGapTheyAreDroppedIn(int from, int gap, string expected)
		{
			ProjectDescription project = Project();
			Assert.IsTrue(project.MoveStarred(from, gap));
			Assert.AreEqual(expected, Starred(project));
		}

		// Dropped in the gap on either side of where it already is: nothing changes.
		[TestCase(1, 1)]
		[TestCase(1, 2)]
		[TestCase(-1, 0)]
		[TestCase(9, 0)]
		public void DroppingAStarredItemWhereItIsChangesNothing(int from, int gap)
		{
			ProjectDescription project = Project();
			Assert.IsFalse(project.MoveStarred(from, gap));
			Assert.AreEqual("IN/OUT,NAND,CLOCK,BASIC", Starred(project));
		}

		[Test]
		public void StarredItemsAreFoundByNameAndKind()
		{
			ProjectDescription project = Project();
			Assert.AreEqual(3, project.StarredIndex("basic", true));
			Assert.AreEqual(-1, project.StarredIndex("BASIC", false));
			Assert.AreEqual(1, project.StarredIndex("NAND", false));
		}

		[TestCase("AND", 3, "NOT,NAND,AND,TRI-STATE BUFFER")]
		[TestCase("AND", 4, "NOT,NAND,TRI-STATE BUFFER,AND")]
		[TestCase("TRI-STATE BUFFER", 0, "TRI-STATE BUFFER,AND,NOT,NAND")]
		[TestCase("nand", 1, "AND,NAND,NOT,TRI-STATE BUFFER")]
		public void AChipMovesWithinItsCollection(string chip, int gap, string expected)
		{
			ProjectDescription project = Project();
			Assert.IsTrue(project.MoveChipToCollection(chip, project.FindCollection("BASIC"), gap));
			Assert.AreEqual(expected, Chips(project, "BASIC"));
			Assert.AreEqual(4, project.FindCollection("BASIC").Chips.Count);
		}

		[TestCase(0)]
		[TestCase(1)]
		public void DroppingAChipWhereItIsChangesNothing(int gap)
		{
			ProjectDescription project = Project();
			Assert.IsFalse(project.MoveChipToCollection("AND", project.FindCollection("BASIC"), gap));
			Assert.AreEqual("AND,NOT,NAND,TRI-STATE BUFFER", Chips(project, "BASIC"));
		}

		[Test]
		public void AChipMovedToAnotherCollectionLeavesTheOneItWasIn()
		{
			ProjectDescription project = Project();
			Assert.IsTrue(project.MoveChipToCollection("KEY", project.FindCollection("BASIC"), 1));
			Assert.AreEqual("AND,KEY,NOT,NAND,TRI-STATE BUFFER", Chips(project, "BASIC"));
			Assert.AreEqual("IN-1,OUT-1", Chips(project, "IN/OUT"));

			// A gap past the end puts it last.
			Assert.IsTrue(project.MoveChipToCollection("ADDER", project.FindCollection("IN/OUT"), 99));
			Assert.AreEqual("IN-1,OUT-1,ADDER", Chips(project, "IN/OUT"));
			Assert.AreEqual("", Chips(project, "OTHER"));
		}

		[Test]
		public void AChipInNoCollectionYetIsAdded()
		{
			ProjectDescription project = Project();
			Assert.IsTrue(project.MoveChipToCollection("MY CHIP", project.FindCollection("OTHER"), 0));
			Assert.AreEqual("MY CHIP,ADDER", Chips(project, "OTHER"));
		}

		[Test]
		public void CollectionsAreFoundByName()
		{
			ProjectDescription project = Project();
			Assert.AreEqual("IN/OUT", project.FindCollection("in/out").Name);
			Assert.IsNull(project.FindCollection("NOPE"));
		}
	}
}
