using System;
using UnityEditor;

namespace Sanctuary.Editor.Attributes
{
	/// <summary>
	/// One selectable implementation, with its presentation precomputed.
	/// </summary>
	/// <remarks>
	/// Built once per base type and cached by <see cref="SubclassPickerDrawer"/>, so the strings
	/// here are never rebuilt during an OnGUI frame.
	/// </remarks>
	internal readonly struct SubclassCandidate
	{
		/// <summary>
		/// Null for the row that clears the field.
		/// </summary>
		public readonly Type Type;

		public readonly string DisplayName;

		/// <summary>
		/// The submenu: the last part of the namespace. Empty without a namespace.
		/// </summary>
		public readonly string Group;

		/// <summary>
		/// Sorts by group, then by name.
		/// </summary>
		public readonly string SortKey;

		public SubclassCandidate(Type type)
		{
			string space = type.Namespace ?? string.Empty;

			Type = type;
			DisplayName = ObjectNames.NicifyVariableName(type.Name);
			Group = space[(space.LastIndexOf('.') + 1)..];
			SortKey = Group + "/" + DisplayName;
		}
	}
}