using System;
using System.Collections.Generic;

using ACE.Entity.Enum;
using ACE.Server.Managers;

namespace ACE.Server.WorldObjects
{
    partial class Creature
    {
        /// <summary>
        /// Project ACX: monster attack skills, the ones that decide whether a monster's attack lands (JJ 2026-12-13: "lets leave
        /// damage as is but turn up their attack skills so they land more hits"). Defenses are left alone, so monsters are as
        /// easy to hit as before; damage and health are unchanged.
        /// </summary>
        private static readonly HashSet<Skill> AcxAttackSkills = new()
        {
            Skill.Axe, Skill.Bow, Skill.Crossbow, Skill.Dagger, Skill.Mace, Skill.Sling, Skill.Spear, Skill.Staff, Skill.Sword,
            Skill.ThrownWeapon, Skill.UnarmedCombat, Skill.TwoHandedCombat, Skill.HeavyWeapons, Skill.LightWeapons,
            Skill.FinesseWeapons, Skill.MissileWeapons, Skill.DualWield, Skill.DirtyFighting, Skill.SneakAttack,
            Skill.WarMagic, Skill.LifeMagic, Skill.VoidMagic, Skill.CreatureEnchantment, Skill.ItemEnchantment,
        };

        /// <summary>
        /// Called once from the constructor: every non-player creature's attack skills times acx_mob_attack_skill_scale
        /// (a monster is a fresh object each spawn, so this never stacks)
        /// </summary>
        private void AcxScaleAttackSkills()
        {
            if (this is Player || this is CombatPet || Skills.Count == 0)
                return;
            var scale = PropertyManager.GetDouble("acx_mob_attack_skill_scale").Item;
            if (scale == 1.0 || scale <= 0)
                return;
            foreach (var (skill, value) in Skills)
                if (AcxAttackSkills.Contains(skill) && value.InitLevel > 0)
                    value.InitLevel = (uint)Math.Round(value.InitLevel * scale);
        }
    }
}
