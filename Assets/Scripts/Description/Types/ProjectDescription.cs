using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace DLS.Description
{
	public struct ProjectDescription
	{
		public string ProjectName;
		public string DLSVersion_LastSaved;
		public string DLSVersion_EarliestCompatible;
		public DateTime CreationTime;
		public DateTime LastSaveTime;

		// Prefs
		public int Prefs_MainPinNamesDisplayMode;
		public int Prefs_ChipPinNamesDisplayMode;
		public int Prefs_GridDisplayMode;
		public int Prefs_Snapping;
		public int Prefs_StraightWires;
		public bool Prefs_SimPaused;
		public int Prefs_SimTargetStepsPerSecond;
		public int Prefs_SimStepsPerClockTick;
		// True: the project runs at its own speed. False: at the speed set for all projects in
		// the app settings. Missing (saved by an older version): see SimulationSpeed.ApplyShared.
		public bool? Prefs_SimOwnClockSpeed;

		// List of all player-created chips (in order of creation -- oldest first)
		public string[] AllCustomChipNames;

		public List<StarredItem> StarredList;
		public List<ChipCollection> ChipCollections;

		// Chip opened when the project is opened (empty: a new blank chip).
		public string StartupChipName;

		// ---- Helper functions ----
		public bool IsStarred(string chipName, bool isCollection)
		{
			foreach (StarredItem item in StarredList)
			{
				if (item.IsCollection == isCollection && ChipDescription.NameMatch(chipName, item.Name)) return true;
			}

			return false;
		}

		public int StarredIndex(string name, bool isCollection)
		{
			for (int i = 0; i < StarredList.Count; i++)
			{
				if (StarredList[i].IsCollection == isCollection && ChipDescription.NameMatch(name, StarredList[i].Name)) return i;
			}

			return -1;
		}

		// Moves a starred item to a gap between items: 0 is before the first, Count after the
		// last, counted as the list is before the move. Returns whether the order changed.
		public bool MoveStarred(int from, int gap)
		{
			if (from < 0 || from >= StarredList.Count) return false;
			int to = Math.Clamp(gap > from ? gap - 1 : gap, 0, StarredList.Count - 1);
			if (to == from) return false;

			StarredItem item = StarredList[from];
			StarredList.RemoveAt(from);
			StarredList.Insert(to, item);
			return true;
		}

		// Puts a chip into a gap of a collection (0 before its first chip, Count after its last,
		// counted as the collection is before the move). A chip is in one collection only, so it
		// leaves the one it was in. Returns whether anything changed.
		public bool MoveChipToCollection(string chipName, ChipCollection target, int gap)
		{
			string before = string.Join("\n", target.Chips);
			bool leftOther = false;
			string stored = chipName; // as the collection spells it
			int insertAt = Math.Clamp(gap, 0, target.Chips.Count);

			foreach (ChipCollection collection in ChipCollections)
			{
				for (int i = collection.Chips.Count - 1; i >= 0; i--)
				{
					if (!ChipDescription.NameMatch(collection.Chips[i], chipName)) continue;
					stored = collection.Chips[i];
					if (collection == target)
					{
						if (i < insertAt) insertAt--;
					}
					else leftOther = true;

					collection.Chips.RemoveAt(i);
				}
			}

			target.Chips.Insert(Math.Clamp(insertAt, 0, target.Chips.Count), stored);
			return leftOther || before != string.Join("\n", target.Chips);
		}

		public ChipCollection FindCollection(string name)
		{
			if (ChipCollections == null) return null;
			foreach (ChipCollection collection in ChipCollections)
			{
				if (ChipDescription.NameMatch(collection.Name, name)) return collection;
			}

			return null;
		}
	}

	public struct StarredItem
	{
		public string Name;
		public bool IsCollection;

		// Cached displayed strings to avoid allocations. (Not serialized, just regenerated on load)
		[JsonIgnore] string bottomBar_collectionDisplayNameOpen;
		[JsonIgnore] string bottomBar_collectionDisplayNameClosed;


		public StarredItem(string name, bool isCollection) : this()
		{
			Name = name;
			IsCollection = isCollection;

			CacheDisplayStrings();
		}

		public void CacheDisplayStrings()
		{
			bottomBar_collectionDisplayNameOpen = "\u25b4<halfSpace>" + Name;
			bottomBar_collectionDisplayNameClosed = "\u25b8<halfSpace>" + Name;
		}

		public string GetDisplayStringForBottomBar(bool open)
		{
			if (IsCollection) return open ? bottomBar_collectionDisplayNameOpen : bottomBar_collectionDisplayNameClosed;
			return Name;
		}
	}

	public class ChipCollection
	{
		public readonly List<string> Chips;
		[JsonIgnore] string displayName_closed;
		[JsonIgnore] string displayName_empty;

		// Cached displayed strings to avoid allocations. (Not serialized, just regenerated on load)
		[JsonIgnore] string displayName_open;
		public bool IsToggledOpen;
		public string Name;

		public ChipCollection(string name, params string[] chips)
		{
			Name = name;
			Chips = new List<string>(chips);
			UpdateDisplayStrings();
		}

		public void UpdateDisplayStrings()
		{
			displayName_open = "\u25bc " + Name;
			displayName_closed = "\u25b6 " + Name;
			displayName_empty = "\u25cc " + Name;
		}

		public string GetDisplayString()
		{
			if (Chips.Count == 0) return displayName_empty;
			return IsToggledOpen ? displayName_open : displayName_closed;
		}
	}
}