# ⚡ CrazyRef Tool

A Unity Editor tool that helps you instantly find **which GameObjects in your scene are referencing any selected object** through their Inspector fields.

No more manually clicking every script to hunt down who's holding a reference.

---

## Installation

1. Copy the `CrazyRefTool` folder into your Unity project's `Assets` directory:

```
Assets/
└── CrazyRefTool/
    └── Editor/
        ├── CrazyRefToolWindow.cs
        ├── CrazyRefScanner.cs
        ├── CrazyRefHighlighter.cs
        └── CrazyRefContextMenu.cs
```

2. Unity will automatically compile the scripts. No additional setup needed.

> ⚠️ The `Editor` folder is required — Unity only compiles editor-only scripts placed inside a folder named `Editor`.

---

## How to Use

### Option 1 — Right-click in the Hierarchy (Quickest)

1. Right-click any **GameObject** in the Hierarchy panel
2. Select **CrazyRef ⚡ Find References**
3. The tool window opens and immediately shows all results

### Option 2 — Open the Tool Window Manually

1. Go to **Window → CrazyRef Tool ⚡**
2. Drag any GameObject from the Hierarchy into the **Target Object** field
3. Click **Find**

---

## Reading the Results

Each result card shows:

| Field | What it means |
|-------|---------------|
| **Object Name** | The GameObject that holds the reference |
| **Script** | The MonoBehaviour/script component on that object |
| **Field** | The variable name in the script that points to your target |

Click any result card to **select and ping** that object in the Hierarchy.

---

## Highlighting in the Hierarchy

After a scan, you'll see a **"Highlight in Hierarchy"** button appear above the results.

- Click it → referenced objects get a **green highlight** in the Hierarchy panel
- Click it again → highlights are removed
- **Clear** button also removes all highlights

Highlighting is intentionally **manual** — results load first so you can read them, then highlight when you want the visual overview.

---

## What It Scans

CrazyRef scans all **serialized Inspector fields** across every GameObject in the active scene:

- `public` fields on MonoBehaviours
- `private` fields marked with `[SerializeField]`
- Supports `GameObject`, `Transform`, `Component` references
- Also handles arrays and `List<>` of the above types

> The current version scans **Inspector references only** (drag-and-drop fields). Prefab references and project asset references are planned for future tabs.

---

## File Structure

```
CrazyRefTool/
└── Editor/
    ├── CrazyRefToolWindow.cs     — The main UI window
    ├── CrazyRefScanner.cs        — Scanning & reference detection logic
    ├── CrazyRefHighlighter.cs    — Hierarchy color highlighting
    └── CrazyRefContextMenu.cs    — Right-click context menu entry
```

Each file has a single responsibility, making it easy to extend or modify individual parts.

---

## Expanding the Tool (For Developers)

The tool is built to be expanded. Here's where to add things:

- **New scan types** (e.g. Prefab Refs, Asset Refs) → add methods to `CrazyRefScanner.cs`
- **New tabs** → uncomment and add entries to the `_tabs` array in `CrazyRefToolWindow.cs`
- **Different highlight colors** → edit the color constants at the top of `CrazyRefHighlighter.cs`

---

## Requirements

- Unity **2020.3** or newer
- No third-party packages required

---

Made with ⚡ by CrazyRef Tool