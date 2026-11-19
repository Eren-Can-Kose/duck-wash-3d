using System;
using System.Collections.Generic;
using DuckWash.Economy;
using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Cosmetics
{
    /// <summary>
    /// Owns bought cosmetics and the one worn per category, and recolours the tub, water, foam and held tool.
    /// Persists itself in PlayerPrefs (cosmetic.&lt;id&gt; and cosmetic_eq.&lt;category&gt;).
    /// </summary>
    public class CosmeticManager : MonoBehaviour
    {
        const string OwnedPrefix = "cosmetic.", EquippedPrefix = "cosmetic_eq.";
        static readonly int TubColorId = Shader.PropertyToID("baseColorFactor");
        static readonly int ShallowId = Shader.PropertyToID("_ShallowColor");
        static readonly int DeepId = Shader.PropertyToID("_DeepColor");

        [SerializeField] CosmeticDefinition[] cosmetics;
        [SerializeField] Wallet wallet;
        [SerializeField] Renderer[] tubRenderers;
        [SerializeField] Renderer water;
        [SerializeField] ParticleSystem foam;
        [SerializeField] ItemVisuals itemVisuals;

        readonly HashSet<CosmeticDefinition> owned = new HashSet<CosmeticDefinition>();
        readonly Dictionary<CosmeticCategory, CosmeticDefinition> equipped = new Dictionary<CosmeticCategory, CosmeticDefinition>();
        Color defaultShallow, defaultDeep, defaultFoam;

        public IReadOnlyList<CosmeticDefinition> Cosmetics => cosmetics;
        public event Action Changed;

        public bool IsOwned(CosmeticDefinition cosmetic) => cosmetic.Cost == 0 || owned.Contains(cosmetic);
        public bool IsEquipped(CosmeticDefinition cosmetic) => equipped.TryGetValue(cosmetic.Category, out var worn) && worn == cosmetic;

        void Awake()
        {
            defaultShallow = water.sharedMaterial.GetColor(ShallowId);
            defaultDeep = water.sharedMaterial.GetColor(DeepId);
            defaultFoam = foam.main.startColor.color;
            foreach (CosmeticDefinition cosmetic in cosmetics)
            {
                if (PlayerPrefs.GetInt(OwnedPrefix + cosmetic.Id, 0) == 1) owned.Add(cosmetic);
                if (PlayerPrefs.GetString(EquippedPrefix + cosmetic.Category, "") == cosmetic.Id && IsOwned(cosmetic)) equipped[cosmetic.Category] = cosmetic;
            }
            foreach (CosmeticDefinition cosmetic in cosmetics)
                if (cosmetic.Cost == 0 && !equipped.ContainsKey(cosmetic.Category)) equipped[cosmetic.Category] = cosmetic;
        }

        void Start() => ApplyAll();

        /// <summary>Buys (if needed) and wears a cosmetic.</summary>
        public bool BuyOrEquip(CosmeticDefinition cosmetic)
        {
            if (!IsOwned(cosmetic))
            {
                if (!wallet.TrySpend(cosmetic.Cost)) return false;
                owned.Add(cosmetic);
                PlayerPrefs.SetInt(OwnedPrefix + cosmetic.Id, 1);
            }
            equipped[cosmetic.Category] = cosmetic;
            PlayerPrefs.SetString(EquippedPrefix + cosmetic.Category, cosmetic.Id);
            ApplyAll();
            Changed?.Invoke();
            return true;
        }

        void ApplyAll()
        {
            var block = new MaterialPropertyBlock();
            if (equipped.TryGetValue(CosmeticCategory.Tub, out var tub))
                foreach (Renderer tubRenderer in tubRenderers)
                {
                    tubRenderer.GetPropertyBlock(block);
                    block.SetColor(TubColorId, tub.Color);
                    tubRenderer.SetPropertyBlock(block);
                }

            if (equipped.TryGetValue(CosmeticCategory.Water, out var waterLook))
            {
                water.GetPropertyBlock(block);
                bool isDefault = waterLook.Cost == 0;
                block.SetColor(ShallowId, isDefault ? defaultShallow : waterLook.Color);
                block.SetColor(DeepId, isDefault ? defaultDeep : waterLook.SecondColor);
                water.SetPropertyBlock(block);
            }

            if (equipped.TryGetValue(CosmeticCategory.Foam, out var foamLook))
            {
                ParticleSystem.MainModule main = foam.main;
                main.startColor = foamLook.Cost == 0 ? defaultFoam : foamLook.Color;
            }

            if (equipped.TryGetValue(CosmeticCategory.Tool, out var toolLook))
                itemVisuals.ToolTint = toolLook.Cost == 0 ? Color.clear : toolLook.Color;
        }
    }
}
