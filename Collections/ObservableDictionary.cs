using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDTank.Collections
{
	public class ObservableSortedDictionary<TKey, TValue> : ObservableCollection<KeyValuePair<TKey, TValue>>
	   where TKey : IComparable<TKey>
	{
		private SortedDictionary<TKey, TValue> _sortedDictionary = new SortedDictionary<TKey, TValue>();
		public void Add(TKey key, TValue value)
		{
			_sortedDictionary.Add(key, value);
			InsertItem(IndexOfKey(key), new KeyValuePair<TKey, TValue>(key, value));
		}
		public bool Remove(TKey key)
		{
			if (_sortedDictionary.Remove(key))
			{
				RemoveAt(IndexOfKey(key));
				return true;
			}
			return false;
		}
		public TValue this[TKey key]
		{
			get => _sortedDictionary[key];
			set
			{
				if (_sortedDictionary.ContainsKey(key))
				{
					_sortedDictionary[key] = value;
					this[IndexOfKey(key)] = new KeyValuePair<TKey, TValue>(key, value);
				}
				else
				{
					Add(key, value);
				}
			}
		}
		private int IndexOfKey(TKey key)
		{
			int index = 0;
			foreach (var k in _sortedDictionary.Keys)
			{
				if (k.Equals(key)) break;
				index++;
			}
			return index;
		}
	}
}
