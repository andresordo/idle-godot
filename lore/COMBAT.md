# Combat progression

Each character can train **seven combat skills**. Warrior, Ranger, and Mage govern how the character attacks. Flux, Lumen, and Gravis govern the cosmic energy the character channels. Health has its own level and experience across all builds.

For example, a ranger hunting a Gravis creature can infuse a bow with Flux to exploit its weakness. Against a Flux creature, the same ranger can switch to Lumen and keep the accuracy and damage earned through Ranger training.

## What each skill improves

| Skill | What improves as it levels |
| --- | --- |
| Warrior | Melee accuracy and strength, increasing the chance to hit and maximum melee damage. |
| Ranger | Ranged accuracy and strength, increasing the chance to hit and maximum ranged damage. |
| Mage | Spell accuracy and strength, increasing the chance to hit and maximum spell damage. |
| Flux | Power and proficiency with Flux attacks, abilities, and equipment. |
| Lumen | Power and proficiency with Lumen attacks, abilities, and equipment. |
| Gravis | Power and proficiency with Gravis attacks, abilities, and equipment. |
| Health | Maximum hit points across all combat styles. |

Each style combines accuracy and damage into one skill. Attack, Strength, and Defense have no separate XP tracks. Armor and ability effects can provide protection. The three styles share the same [cosmic combat triangle](LORE.md#the-combat-triangle).

### Health and hit points

New characters start with **100/100 HP**. The Health skill determines how maximum HP grows. Damage and healing change current HP within the range from zero to the current maximum. Losing HP leaves Health XP and level intact.

How players earn Health XP, how much maximum HP each level grants, and whether a level-up restores any HP remain open.

## Training through combat

Players specialize through use and can train all seven skills on one character. A Flux-infused sword trains Warrior and Flux. Switching to a Flux-infused bow trains Ranger and Flux. Switching the bow to Lumen trains Ranger and Lumen. Each skill keeps its own XP and level through every change.

Higher levels can unlock weapons, armor, abilities, and infusions. This progression uses skill XP alone, with no additional stat points to allocate. [Chronos](CHRONOS.md) covers idle and offline progression separately.

## Skill levels and equipment bonuses

Equipment requirements check earned skill levels. Combat uses the effective attributes after applying gear bonuses, penalties, and temporary effects. Equipping an item never changes earned XP.

For example, a character with level 70 Flux could have 123 Flux Power while wearing the following equipment. This illustration uses one point of base power per level. The conversion and item values are open for balancing.

| Source | Flux Power | Lumen Power | Gravis Power |
| --- | ---: | ---: | ---: |
| Base power from skill levels | 70 | 35 | 50 |
| Weapon | +25 | 0 | 0 |
| Helmet | +5 | 0 | +5 |
| Chestplate | +15 | −10 | 0 |
| Ring | +8 | 0 | 0 |
| **Effective power** | **123** | **25** | **55** |

The character meets a level 70 Flux requirement. An item requiring level 75 Flux still needs five more levels of training, even with 123 Flux Power.

### Example weapon

**Voidreaver Greatsword** is a legendary two-handed weapon requiring level 60 Warrior and level 70 Flux. It grants +85 attack damage, +32 Flux Power, and −12 Lumen Power. It swings every 2.4 seconds. Its *Devour* passive restores HP equal to 3% of Flux damage dealt.

## Resolving a matchup

The weapon, infusion, or ability determines the energy of the attack. Compare that energy with the target's affinity, regardless of the attacker's highest cosmic level. A warrior, ranger, and mage using Flux all have the same matchup against a Gravis target.

The following damage multipliers illustrate the direction of each advantage. The numbers are provisional.

| Attack energy | Flux target | Lumen target | Gravis target |
| --- | ---: | ---: | ---: |
| Flux | 1.00× | 0.75× | 1.25× |
| Lumen | 1.25× | 1.00× | 0.75× |
| Gravis | 0.75× | 1.25× | 1.00× |

## Ability timing

Flux, Lumen, and Gravis are skills. Using an ability leaves their levels and power intact. HP is the only starting combat resource. The initial design uses cooldowns to pace abilities during idle combat.

For example, a Flux warrior could make a basic attack every 2 seconds, use Void Rend every 6 seconds, and use Devour every 20 seconds. These intervals illustrate how a rotation could repeat without waiting for mana to refill.

If cooldowns alone prove insufficient, Aether could be explored as a shared resource. Its current role is in the [origin story](LORE.md#the-fracture-of-aether).
