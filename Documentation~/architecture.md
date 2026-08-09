# Architecture

## Inventory flow

```mermaid
flowchart TD
    A[ItemDefinition assets] --> B[InventoryManager]
    B --> C[InventoryEntry slots]
    C --> D[ClassicInventoryMenu]
    D --> E[Use / Equip / Examine / Combine / Discard]
    E --> B
```

`ItemDefinition` assets contain immutable configuration. `InventoryEntry` objects contain mutable per-instance state such as quantity and loaded ammunition. `InventoryManager` is the only component that mutates slot contents, which keeps UI and weapon code synchronized through one change event.

## Weapon flow

```mermaid
flowchart TD
    A[Equipped inventory slot] --> B[WeaponController]
    B --> C{Delivery}
    C -->|Hitscan| D[Raycast]
    C -->|Projectile| E[WeaponProjectile]
    D --> F[IWeaponDamageReceiver]
    E --> F
    B --> G[Ammo state in InventoryEntry]
```

Weapon configuration lives in `WeaponDefinition`. Runtime ammunition stays in the equipped inventory entry, so switching weapons preserves each magazine independently. Reserve ammunition remains an ordinary stackable inventory item.

## Combination safety

Combination attempts clone the current slot state before consuming ingredients. If the result cannot fit, the inventory restores the previous state. This prevents a full inventory from silently destroying valid items.

## Input boundary

Core APIs do not read input. `LegacyWeaponInput` and `ClassicInventoryMenu` are optional adapters for the legacy Unity Input Manager. Another input solution can call the same public methods without changing inventory or weapon logic.

## Game integration boundary

The package communicates with project-specific systems through small interfaces:

- `IInventoryItemReceiver` accepts consumable or contextual item effects.
- `IWeaponDamageReceiver` accepts weapon impact data.

This keeps health, armor, enemy AI, animation, and save implementations outside the package.
