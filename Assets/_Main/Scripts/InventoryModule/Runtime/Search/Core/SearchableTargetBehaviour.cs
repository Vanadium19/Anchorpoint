using System;
using System.Collections.Generic;
using UnityEngine;

namespace InventoryModule
{
    public abstract class SearchableTargetBehaviour : MonoBehaviour, ISearchableTarget
    {
        private readonly List<ISearchSection> _sections = new();
        private readonly List<SearchEntry> _entries = new();
        private readonly List<float> _thresholds = new();
        private readonly HashSet<ItemTable> _searchItems = new();
        private readonly HashSet<ItemTable> _revealed = new();

        private int _nextIndex;
        private float _elapsedTime;
        private bool _isSearching;

        public abstract string DisplayName { get; }

        public abstract GameObject UIPrefab { get; }

        public IReadOnlyList<ISearchSection> Sections => _sections;

        public bool IsFullySearched => _nextIndex >= _entries.Count;

        public float ElapsedTime => _elapsedTime;

        public ItemTable CurrentItem => IsFullySearched ? null : _entries[_nextIndex].Item;

        public event Action<ItemTable> ItemRevealed;

        public event Action SearchCompleted;

        public bool IsRevealed(ItemTable item) => item != null && _revealed.Contains(item);

        public bool IsSearchItem(ItemTable item) => item != null && _searchItems.Contains(item);

        public void StartSearch()
        {
            _isSearching = !IsFullySearched;
            OnSearchStarted();
        }

        public void StopSearch()
        {
            _isSearching = false;
            OnSearchStopped();
        }

        public void TickSearch(float deltaTime)
        {
            if (!_isSearching || IsFullySearched)
                return;

            _elapsedTime += Mathf.Max(0f, deltaTime);

            while (!IsFullySearched && _elapsedTime >= _thresholds[_nextIndex])
                RevealNext();

            if (!IsFullySearched)
                return;

            _isSearching = false;
            OnSearchCompleted();
            SearchCompleted?.Invoke();
        }

        protected void AddSection(SearchSection section)
        {
            if (section == null || _sections.Contains(section))
                return;

            _sections.Add(section);
        }

        protected void ClearSections() => _sections.Clear();

        protected void BuildSearchQueue()
        {
            _entries.Clear();
            _thresholds.Clear();
            _searchItems.Clear();
            _revealed.Clear();
            _nextIndex = 0;
            _elapsedTime = 0f;
            _isSearching = false;

            var threshold = 0f;

            foreach (var section in _sections)
            {
                foreach (var item in section.Items)
                {
                    if (item == null)
                        continue;

                    var duration = Mathf.Max(0.05f, item.ItemDataSo.SearchDuration);
                    threshold += duration;
                    _entries.Add(new SearchEntry(section, item, duration));
                    _thresholds.Add(threshold);
                    _searchItems.Add(item);
                }
            }
        }

        protected virtual void OnSearchStarted() { }

        protected virtual void OnSearchStopped() { }

        protected virtual void OnItemRevealed(ItemTable item) { }

        protected virtual void OnSearchCompleted() { }

        private void RevealNext()
        {
            var entry = _entries[_nextIndex];
            _nextIndex++;

            if (_revealed.Add(entry.Item))
            {
                OnItemRevealed(entry.Item);
                ItemRevealed?.Invoke(entry.Item);
            }
        }
    }
}

