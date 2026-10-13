using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongChiMin.Shared
{
    public enum SlotEntityType
    {
        Unlocked,
        Locked,
        Unlockable,
        Rentable,
    }

    public enum BoosterType
    {
        Finger,
        Hammer,
        Shuffle
    }

    public struct SlotData
    {
        public int Index;
        public SlotEntityType Type;
        public List<int> CoinIndices; // Danh sách các chỉ số của CoinEntity được đặt trong slot này
        public SlotData(int index, SlotEntityType type, List<int> coinIndices = null)
        {
            Index = index;
            Type = type;

            CoinIndices = coinIndices ?? new List<int>();
        }        
    }

    public struct BoosterData
    {
        public BoosterType BoosterType;
        public int Quantity;

        public BoosterData(BoosterType type, int quantity)
        {
            BoosterType = type;
            Quantity = quantity;
        }
    }

    [Serializable]
    public class PlayerSave
    {
        public PlayerSave()
        {
            for(int i = 0; i < 15; i++)
            {
                if (i == 0)
                {
                    List<int> intial = new List<int> { 1, 1, 1, 1};
                    Slots.Add(new SlotData(i, SlotEntityType.Unlocked, intial));
                }
                else if(i == 1)
                {
                    List<int> intial = new List<int> { 1, 1, 1, 1, 1, 1};
                    Slots.Add(new SlotData(i, SlotEntityType.Unlocked, intial));
                }
                else if(i == 2)
                {
                    List<int> intial = new List<int> { 2, 2, 2, 2};
                    Slots.Add(new SlotData(i, SlotEntityType.Unlocked, intial));
                }
                else if(i == 3)
                {
                    List<int> intial = new List<int> { 2 };
                    Slots.Add(new SlotData(i, SlotEntityType.Unlocked, intial));
                }
                else if(i == 4)
                {
                    List<int> intial = new List<int> { 2, 2, 2 };
                    Slots.Add(new SlotData(i, SlotEntityType.Unlocked, intial));
                }
                else
                {
                    Slots.Add(new SlotData(i, SlotEntityType.Locked));
                }
            }

            Boosters.Add(new BoosterData(BoosterType.Finger, 3));
            Boosters.Add(new BoosterData(BoosterType.Hammer, 3));
            Boosters.Add(new BoosterData(BoosterType.Shuffle, 3));

            IsDirty = true;
        }

        public event Action<PlayerSave> OnDataChanged;
        public bool IsDirty = false;
        public List<SlotData> Slots = new List<SlotData>();
        public List<BoosterData> Boosters = new List<BoosterData>();

        public void SetDirty(bool dirty)
        {
            IsDirty = dirty;
            OnDataChanged?.Invoke(this);
        }

        public void DecreaseBoosterQuantity(BoosterType boosterType, int amount)
        {
            for (int i = 0; i < Boosters.Count; i++)
            {
                if (Boosters[i].BoosterType == boosterType)
                {
                    Boosters[i] = new BoosterData(boosterType, Mathf.Max(0, Boosters[i].Quantity - amount));
                    SetDirty(true);
                    return;
                }
            }
        }
    }
}