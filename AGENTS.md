# Project Instructions

## Rooftop Props Kit

- 1:1 meter scale greybox rooftop prop prefabs live in `Assets/Kit/Props/` (with shared materials in `Assets/Kit/Props/Materials/` and procedural meshes in `Assets/Kit/Props/Meshes/`).
- **Shared Materials:** Most prop prefabs share the `.mat` files in `Assets/Kit/Props/Materials/`, so changing a material's color or texture will update all prefabs that use it. To customize a single prefab independently, assign or duplicate a separate `.mat` for that prefab's renderers (or `ModularLinearProp` material slots).
- Linear/extendable props (fences, solid hoarding, straight parapets, straight guardrails, clotheslines, straight cornices, truss/plank bridges, glass windscreens, acoustic screens, walkway pads, conduit runs, string-light spans, temporary timber rails, roof shed tunnels, and rebar columns/shear walls) use the `RisingTide.Kit.ModularLinearProp` component (`Assets/Scripts/Kit/ModularLinearProp.cs`)—adjust `length` (and `height` / `rebarHeight` on rebar props) in the Inspector or call `Rebuild()` instead of scaling `Transform.localScale`.
