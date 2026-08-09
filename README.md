# Euclid War Inventory and Weapons

A modular Unity package containing a limited-slot inventory menu inspired by classic survival games and a configurable first-person weapon pipeline.

## Relationship to the portfolio case study

The [Euclid Wars case study](https://kendarte.github.io/projects/euclid-wars/) documents a playable first-person narrative vertical slice: exploration, environmental feedback, dialogue choices, objective UI, and progression.

This repository is a separate companion implementation for classic inventory and first-person weapon mechanics. It extends the project's technical direction, but it is not presented as the source code powering the footage in the vertical-slice case study.

Euclid Wars was developed independently by Kendall Angulo Jhonson. This companion package is maintained as a separate portfolio code sample.

## Requirements

- Unity 2021.3 or newer
- Unity UI (`com.unity.ugui`)
- Legacy Input Manager enabled for the optional input drivers

The package does not depend on a specific player controller, health component, save framework, or rendering pipeline.

## Systems

### Classic inventory

- Fixed slot capacity
- Stackable items and ammunition
- Use, equip, examine, combine, and discard commands
- Key-item discard protection
- Transactional combinations: ingredients are restored if the result cannot fit
- Per-instance loaded ammunition for weapons
- JSON capture and restore through an item database
- Optional time pause, cursor management, and gameplay-component suspension

### Weapons

- Semi-automatic and automatic firing
- Hitscan and projectile delivery
- Configurable damage, range, cadence, spread, pellets, and collision mask
- Magazine and reserve-ammunition management
- Timed reload with cancellation when the equipped weapon changes
- Optional weapon model, muzzle flash, and audio hooks
- Interface-based damage delivery
- Legacy Input Manager driver

## Package layout

```text
Runtime/
├── Inventory/   Item data, slots, recipes, persistence, pickups
├── UI/          Classic menu, examination viewer, slot views, ammo HUD
└── Weapons/     Weapon data, controller, projectiles, damage contracts
```

## Installation

Copy this folder into the project's `Packages` directory, or select **Window → Package Manager → Add package from disk** and choose `package.json`.

## Player setup

1. Add `InventoryManager` to the player root.
2. Add `WeaponController` and `LegacyWeaponInput` to the player or weapon rig.
3. Assign the player camera, muzzle transform, optional weapon visual root, and inventory reference.
4. Add the existing `ControlPrimeraPersona` and `LegacyWeaponInput` components to the menu's **Behaviours To Disable** list.
5. Implement `IWeaponDamageReceiver` on damageable targets.
6. Implement `IInventoryItemReceiver` on the player or another item-use target.

## Item assets

Create assets from the Unity **Assets → Create → Euclid War** menu:

- `Inventory/Item`
- `Inventory/Consumable`
- `Inventory/Combination Recipe`
- `Inventory/Item Database`
- `Weapons/Weapon`

Every item needs a unique `itemId`. Add every persistent item to the `ItemDatabase` used when restoring inventory JSON.

### Ammunition

Create a regular `ItemDefinition`, set its category to **Ammunition**, and give it a stack size greater than one. Assign that asset to the weapon's **Ammunition Item** field.

### Consumables

Create a `ConsumableItemDefinition`, set an effect ID and value, and enable **Consume On Use**. The player-side `IInventoryItemReceiver` decides whether the effect succeeds. Failed uses do not consume the item.

## Classic menu setup

Create a Canvas containing:

- a `CanvasGroup` for the menu root;
- a `GridLayoutGroup` for inventory slots;
- a slot prefab containing `Button`, `InventorySlotView`, icon, quantity label, selection marker, and equipped marker;
- name, description, and status labels;
- Use, Equip, Examine, Combine, Discard, and Close buttons;
- an optional examination panel with `ItemExamineViewer`.

Add `ClassicInventoryMenu` to a persistent active object and assign those references. The menu defaults to `Tab`; Unity's EventSystem handles keyboard and controller navigation once a slot button is selected.

## Weapon integration

`WeaponController` reacts when the inventory equips a `WeaponDefinition`. Firing and reloading can be called directly:

```csharp
weaponController.TryFire();
weaponController.TryReload();
```

`LegacyWeaponInput` maps `Fire1` and the `R` key to those calls. Remove or disable it when another input layer owns weapon commands.

Implement damage without a dependency on the target's health system:

```csharp
public class Damageable : MonoBehaviour, IWeaponDamageReceiver
{
    public void ReceiveWeaponDamage(WeaponDamageInfo info)
    {
        health -= info.damage;
    }
}
```

## Saving

```csharp
string json = inventory.CaptureStateJson(true);
inventory.RestoreStateJson(json, itemDatabase);
```

The snapshot stores item IDs, quantities, loaded ammunition, and the equipped slot. File I/O remains the responsibility of the game's save system.

## Extension points

- Subclass `ItemDefinition` for new item behaviors.
- Implement `IInventoryItemReceiver` for consumables or contextual use.
- Implement `IWeaponDamageReceiver` for health, armor, destructibles, or reaction systems.
- Subscribe to the exposed UnityEvents for animation, sound, camera, UI, and VFX responses.

Additional design notes are available in [`Documentation~/architecture.md`](Documentation~/architecture.md).

## Project links

- [Euclid Wars case study](https://kendarte.github.io/projects/euclid-wars/)
- [Kendall Angulo Jhonson — portfolio](https://kendarte.github.io/)
