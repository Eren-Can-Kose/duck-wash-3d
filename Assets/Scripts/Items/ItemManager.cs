using System;
using System.Collections.Generic;
using DuckWash.Economy;
using UnityEngine;

namespace DuckWash.Items
{
    /// <summary>Owns which market items are bought and which tool is held, and the brush multipliers they give.</summary>
    public class ItemManager : MonoBehaviour
    {
        [SerializeField] ItemDefinition[] items;
        [SerializeField] Wallet wallet;

        readonly HashSet<ItemDefinition> owned = new HashSet<ItemDefinition>();

        public event Action Changed;

        public IReadOnlyList<ItemDefinition> Items => items;
        public ItemDefinition EquippedTool { get; private set; }

        public const int BaseCarryCapacity = 4;

        public float StrengthMultiplier => Multiplier(item => item.StrengthMultiplier);
        public float RadiusMultiplier => Multiplier(item => item.RadiusMultiplier);

        /// <summary>Maximum dirty ducks the player character can carry at once from the pile.</summary>
        public int CarryCapacity
        {
            get
            {
                int best = BaseCarryCapacity;
                foreach (ItemDefinition item in owned)
                    if (item.CarryCapacity > best) best = item.CarryCapacity;
                return best;
            }
        }

        /// <summary>Character walk speed multiplier from owned carry equipment.</summary>
        public float MoveSpeedMultiplier
        {
            get
            {
                float bonus = 0f;
                foreach (ItemDefinition item in owned)
                    if (item.MoveSpeedBonus > bonus) bonus = item.MoveSpeedBonus;
                return 1f + bonus;
            }
        }

        /// <summary>0 = hands, 1 = bag, 2 = basket, 3 = rolling cart.</summary>
        public int CarryTier
        {
            get
            {
                int cap = CarryCapacity;
                if (cap >= 32) return 3;
                if (cap >= 16) return 2;
                if (cap >= 8) return 1;
                return 0;
            }
        }

        // GameSave may call Load before or after this Awake, so neither may undo the other.
        void Awake()
        {
            AddFreeItems();
            if (EquippedTool == null) EquippedTool = FirstOwnedTool();
        }

        void AddFreeItems()
        {
            foreach (ItemDefinition item in items)
                if (item.Cost == 0) owned.Add(item);
        }

        public bool IsOwned(ItemDefinition item) => owned.Contains(item);

        /// <summary>Buys an item; a newly bought tool is equipped straight away.</summary>
        public bool TryBuy(ItemDefinition item)
        {
            if (IsOwned(item) || !wallet.TrySpend(item.Cost)) return false;
            owned.Add(item);
            if (item.Kind == ItemDefinition.ItemKind.Tool) EquippedTool = item;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Gives an item for free (e.g. from a pack); a tool is equipped straight away.</summary>
        public void Grant(ItemDefinition item)
        {
            owned.Add(item);
            if (item.Kind == ItemDefinition.ItemKind.Tool) EquippedTool = item;
            Changed?.Invoke();
        }

        public bool Equip(ItemDefinition item)
        {
            if (item.Kind != ItemDefinition.ItemKind.Tool || !IsOwned(item) || EquippedTool == item) return false;
            EquippedTool = item;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Restores saved state.</summary>
        public void Load(Func<ItemDefinition, bool> isOwned, string equippedId)
        {
            AddFreeItems();
            foreach (ItemDefinition item in items)
                if (isOwned(item)) owned.Add(item);

            EquippedTool = FirstOwnedTool();
            foreach (ItemDefinition item in items)
                if (item.Id == equippedId && item.Kind == ItemDefinition.ItemKind.Tool && IsOwned(item)) EquippedTool = item;

            Changed?.Invoke();
        }

        ItemDefinition FirstOwnedTool()
        {
            foreach (ItemDefinition item in items)
                if (item.Kind == ItemDefinition.ItemKind.Tool && IsOwned(item)) return item;
            return null;
        }

        float Multiplier(Func<ItemDefinition, float> value)
        {
            float result = EquippedTool != null ? value(EquippedTool) : 1f;
            foreach (ItemDefinition item in owned)
                if (item.Kind == ItemDefinition.ItemKind.Facility) result *= value(item);
            return result;
        }
    }
}
