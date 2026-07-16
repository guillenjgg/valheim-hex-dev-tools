using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HexDevTools
{
    internal class PrefabSearchService
    {
        private readonly List<string> _prefabNames = new List<string>();

        internal void CachePrefabNames()
        {
            _prefabNames.Clear();

            if (ZNetScene.instance == null)
            {

                return;
            }

            foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
            {
                if (prefab == null || string.IsNullOrWhiteSpace(prefab.name))
                {
                    continue;
                }

                _prefabNames.Add(prefab.name);
            }

            List<string> distinctNames = _prefabNames
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            _prefabNames.Clear();
            _prefabNames.AddRange(distinctNames);

            Jotunn.Logger.LogInfo(
                $"Cached {_prefabNames.Count} prefab names.");
        }

        internal List<string> FindMatches(
            string input,
            int maxResults = 10)
        {
            string searchText = GetPrefabSearchText(input);

            if (string.IsNullOrWhiteSpace(searchText))
            {
                return new List<string>();
            }

            return _prefabNames
                .Where(name =>
                    name.IndexOf(
                        searchText,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                .Take(maxResults)
                .ToList();
        }

        internal static string GetPrefabSearchText(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            string trimmed = input.TrimStart();
            int firstSpaceIndex = trimmed.IndexOf(' ');

            return firstSpaceIndex >= 0
                ? trimmed.Substring(0, firstSpaceIndex)
                : trimmed;
        }

        internal static string ReplacePrefabName(
            string input,
            string prefabName)
        {
            if (string.IsNullOrWhiteSpace(prefabName))
            {
                return input;
            }

            if (string.IsNullOrWhiteSpace(input))
            {
                return prefabName;
            }

            string trimmed = input.TrimStart();
            int firstSpaceIndex = trimmed.IndexOf(' ');

            if (firstSpaceIndex < 0)
            {
                return prefabName;
            }

            string arguments = trimmed.Substring(firstSpaceIndex);

            return prefabName + arguments;
        }
    }
}