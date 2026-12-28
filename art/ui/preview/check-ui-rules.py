"""Checks visual v2's UI files against the rules the client's EditMode tests read from the files as text, so a broken rule shows up before
anyone opens Unity: SharedLookTests (Common.uss imported, no colour or font-size literal in a screen stylesheet, every token defined, every
button a .btn, touch targets of 40 and 32 (48 for btn--lg) and no button size under 32, every kit class defined, CR-0014), MobileLayoutTests (one scroll direction, wide panels can shrink, the portrait HUD and dock
tokens) and the layout tests (every element name and type the views look up, the hidden classes, the pointer rules). It reads the names
from the C# views of the Unity project, so a renamed element fails here too. A layout's names and classes include those of the kit templates
it places with ui:Instance, as Unity builds them (CR-0014-T2).

    python3 art/ui/preview/check-ui-rules.py [UI folder] [Presentation folder]

Defaults: client/CityBuilder/Assets/_Project/Resources/UI and client/CityBuilder/Assets/_Project/Presentation. Exits 1 when a rule fails.
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(os.path.dirname(HERE)))
UI = sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, "client", "CityBuilder", "Assets", "_Project", "Resources", "UI")
CODE = sys.argv[2] if len(sys.argv) > 2 else os.path.join(REPO, "client", "CityBuilder", "Assets", "_Project", "Presentation")
problems = []


def read(name):
    with open(os.path.join(UI, name), encoding="utf-8") as f:
        return f.read()


def no_comments(text):
    return re.sub(r"/\*.*?\*/", "", text, flags=re.S)


def files(ext):
    """The paths, relative to UI, of its files with the extension, the kit's templates in Kit/ included (CR-0014)."""
    found = []
    for root, _, names in os.walk(UI):
        found += [os.path.relpath(os.path.join(root, n), UI).replace(os.sep, "/") for n in names if n.endswith(ext)]
    return sorted(found)


def expanded(path, depth=0):
    """The text of the UXML file at path with the text of every template it places (<ui:Template src> and <ui:Instance template>) added
    after it, as Unity builds the tree: a layout's names and classes include those inside its template instances (CR-0014-T2)."""
    with open(path, encoding="utf-8") as f:
        text = f.read()
    if depth > 5:
        fail(f"{path}: templates nested too deep")
        return text
    sources = dict(re.findall(r'<ui:Template\b[^>]*\bname="([^"]+)"[^>]*\bsrc="([^"]+)"', text))
    for template in re.findall(r'<ui:Instance\b[^>]*\btemplate="([^"]+)"', text):
        if template not in sources:
            fail(f"{path}: an instance of {template}, which the layout does not name with <ui:Template>")
            continue
        source = os.path.normpath(os.path.join(os.path.dirname(path), sources[template]))
        if not os.path.isfile(source):
            fail(f"{path}: the template {template} points at {sources[template]}, which does not exist")
            continue
        text += "\n" + expanded(source, depth + 1)
    return text


def layout(name):
    """A layout of the UI folder, its template instances included."""
    return expanded(os.path.join(UI, name))


def rule(name, selector):
    m = re.search(r"(^|\})\s*" + re.escape(selector) + r"\s*\{([^}]*)\}", no_comments(read(name)))
    if not m:
        problems.append(f"{name}: no rule {selector}")
        return ""
    return m.group(2)


def px(body, prop):
    m = re.search(r"(^|[;\s])" + re.escape(prop) + r"\s*:\s*(\d+)px", body)
    if not m:
        problems.append(f"no {prop} in {{ {body.strip()[:80]} }}")
        return -999
    return int(m.group(2))


def fail(text):
    problems.append(text)


# SharedLookTests --------------------------------------------------------------------------------------------------------------------
screens = [n for n in files(".uss") if n != "Common.uss"]
if len(screens) < 9:
    fail(f"only {len(screens)} screen stylesheets")
for n in files(".uxml"):
    t = read(n)
    if "<Style" in t and '<Style src="Common.uss"' not in t:
        fail(f"{n} does not import Common.uss")
for n in screens:
    t = no_comments(read(n))
    if re.search(r"\brgba?\s*\(|#[0-9a-fA-F]{3,8}\b", t):
        fail(f"{n} writes a colour literal")
    if re.search(r"font-size\s*:\s*\d", t):
        fail(f"{n} writes a font-size literal")
# No pixel size in a screen stylesheet but the HUD's layout numbers that --hud-height is worked out from (SharedLookTests, CR-0014-T2).
SIZES_ALLOWED = {"Hud.uss .hud-panel height", "Hud.uss .narrow-hud .hud-panel height", "Hud.uss .narrow-hud .hud-meta height"}
for n in screens:
    for selector, body in re.findall(r"([^{}]+)\{([^}]*)\}", no_comments(read(n))):
        for prop in re.findall(r"(?<![-\w])((?:min-|max-)?(?:width|height))\s*:\s*\d+px", body):
            if f"{n} {selector.strip()} {prop}" not in SIZES_ALLOWED:
                fail(f"{n} {selector.strip()}: {prop} is a pixel size; use a size token of Common.uss")
defined = set(re.findall(r"(--[a-z0-9-]+)\s*:", no_comments(read("Common.uss"))))
for n in files(".uss"):
    for token in re.findall(r"var\(\s*(--[a-z0-9-]+)", no_comments(read(n))):
        if token not in defined:
            fail(f"{n} uses an undefined token {token}")
buttons = 0
for n in files(".uxml"):
    for b in re.findall(r"<ui:Button\b[^>]*>", read(n)):
        buttons += 1
        if not re.search(r'class="[^"]*\bbtn\b', b):
            fail(f"{n}: a button without .btn: {b}")
if buttons < 13:
    fail(f"only {buttons} buttons")
common = no_comments(read("Common.uss"))
touch = re.search(r"--touch\s*:\s*(\d+)px", common)
if not touch or int(touch.group(1)) != 40:
    fail("--touch is not 40 (CR-0014)")
touch_sm = re.search(r"--touch-sm\s*:\s*(\d+)px", common)
if not touch_sm or int(touch_sm.group(1)) != 32:
    fail("--touch-sm is not 32 (CR-0014)")
floor = int(touch_sm.group(1)) if touch_sm else 32
touch_lg = re.search(r"--touch-lg\s*:\s*(\d+)px", common)
if not touch_lg or int(touch_lg.group(1)) != 48:
    fail("--touch-lg is not 48 (the large button, owner 2026-12-07)")
btn_lg = re.search(r"\.btn--lg\s*\{([^}]*)\}", common)
if not btn_lg or "min-height: var(--touch-lg)" not in btn_lg.group(1):
    fail(".btn--lg is not the large touch target")
# The classes a layout puts on a button (not the shared btn and glyph ones): every pixel size a screen stylesheet gives them is at least the floor.
button_classes = set()
for n in files(".uxml"):
    for cls in re.findall(r'<ui:Button\b[^>]*\bclass="([^"]*)"', read(n)):
        button_classes.update(c for c in cls.split() if not c.startswith(("btn", "glyph")))
# The buttons a view makes in C# (var send = new Button(...); send.AddToClassList("orders-good-send")).
for root, _, names in os.walk(CODE):
    for name in names:
        if not name.endswith(".cs"):
            continue
        code = open(os.path.join(root, name), encoding="utf-8").read()
        for var in re.findall(r"\b(?:var|Button)\s+(\w+)\s*=\s*new\s+Button\b", code):
            for c in re.findall(r"\b" + re.escape(var) + r'\.AddToClassList\("([^"]+)"\)', code):
                if not c.startswith(("btn", "glyph")):
                    button_classes.add(c)
if "orders-good-send" not in button_classes:
    fail("the buttons made in C# were not read")
for n in files(".uss"):
    if n == "Common.uss":
        continue
    for selector, body in re.findall(r"([^{}]+)\{([^}]*)\}", no_comments(read(n))):
        last = [part.strip().split(" ")[-1] for part in selector.split(",")]
        if not any(c in button_classes for part in last for c in re.findall(r"\.([a-z0-9_-]+)", part)):
            continue
        for size in re.findall(r"(?<![-\w])((?:min-)?(?:width|height)\s*:\s*(\d+)px)", body):
            if int(size[1]) < floor:
                fail(f"{n} {selector.strip()}: {size[0]} is under the compact touch target {floor}")
btn = re.search(r"\.btn\s*\{([^}]*)\}", common)
if not btn or "min-height: var(--touch)" not in btn.group(1) or "min-width: var(--touch)" not in btn.group(1):
    fail(".btn is not at least the touch target")
# XML forbids -- inside a comment; Unity then reads the layout only in part (CR-0014).
for n in files(".uxml"):
    for c in re.findall(r"<!--(.*?)-->", read(n), flags=re.S):
        if "--" in c:
            fail(f"{n}: -- inside a comment")
# Every class with a kit stem that a layout or a view uses is defined in Common.uss (CR-0014).
KIT_STEMS = ("btn", "t", "panel", "sheet", "box", "chip", "ribbon", "scrim", "divider", "glyph", "themed-scroll")
defined = set(re.findall(r"\.([a-zA-Z0-9_-]+)", re.sub(r"\{[^}]*\}", "{}", common)))
used = set()
GALLERY = os.path.join(os.path.dirname(CODE), "Editor", "UI", "KitGallery.uxml")
gallery = expanded(GALLERY)
for text in [layout(n) for n in files(".uxml")] + [gallery]:
    for cls in re.findall(r'\bclass="([^"]*)"', text):
        used.update(cls.split())
for root, _, names in os.walk(CODE):
    for name in names:
        if name.endswith(".cs"):
            used.update(re.findall(r'\b(?:AddToClassList|EnableInClassList)\("([^"]+)"', open(os.path.join(root, name), encoding="utf-8").read()))
for c in sorted(used):
    if any(c == stem or c.startswith(stem + "-") for stem in KIT_STEMS) and c not in defined:
        fail(f"{c} is a kit class that Common.uss does not define")
# KitGalleryTests: the gallery shows every block of UiKit.Blocks, those inside its template instances included (not hidden and layer).
with open(os.path.join(CODE, "Ui", "UiKit.cs"), encoding="utf-8") as f:
    blocks_code = re.search(r"Blocks\s*=\s*\{([^}]*)\}", f.read())
blocks = re.findall(r'"([a-z0-9_-]+)"', blocks_code.group(1)) if blocks_code else []
if len(blocks) < 20:
    fail(f"only {len(blocks)} kit blocks read from UiKit.cs")
gallery_classes = set(c for cls in re.findall(r'\bclass="([^"]*)"', gallery) for c in cls.split())
for block in blocks:
    if block not in defined:
        fail(f"the kit block {block} is not defined in Common.uss")
    if block not in gallery_classes and block != "hidden" and not block.startswith("layer"):  # plumbing that cannot be seen
        fail(f"the gallery does not show the kit block {block}")
for n, under in (("Toasts.uss", False), ("Inspector.uss", True), ("Research.uss", True), ("ConnectionBanner.uss", False)):
    t = no_comments(read(n))
    if under and "var(--hud-height)" not in t:
        fail(f"{n} does not start under the HUD by --hud-height")
    if re.search(r"margin-top\s*:\s*(224|124|108)px", t):
        fail(f"{n} writes an old HUD offset")

if "var(--hud-height)" in no_comments(read("ConnectionBanner.uss")):
    fail("the full-screen connection overlay must cover the HUD")
connection = layout("ConnectionBanner.uxml")
for name in ("connection-screen", "connection-blocker"):
    match = re.search(r'name="' + name + r'"\s+class="([^"]+)"', connection)
    if not match or "layer" not in match.group(1).split():
        fail(f"{name} must span the full connection layer")

# MobileLayoutTests --------------------------------------------------------------------------------------------------------------------
views = 0
for n in files(".uxml"):
    for sv in re.findall(r"<ui:ScrollView\b[^>]*>", read(n)):
        views += 1
        if not re.search(r'\bmode="(Vertical|Horizontal)"', sv):
            fail(f"{n}: a scroll view without one direction: {sv}")
if views < 3:
    fail(f"only {views} scroll views")
# A width is a number or a size token of Common.uss (CR-0014-T2: the panels take their widths from tokens).
width_tokens = {t: int(v) for t, v in re.findall(r"(--[a-z0-9-]+)\s*:\s*(\d+)px", no_comments(read("Common.uss")))}
wide = 0
for n in files(".uss"):
    for sel, body in re.findall(r"([^{}]+)\{([^}]*)\}", no_comments(read(n))):
        m = re.search(r"(^|[;\s])width\s*:\s*(?:(\d+)px|var\((--[a-z0-9-]+)\))", body)
        width = (int(m.group(2)) if m.group(2) else width_tokens.get(m.group(3), 0)) if m else 0
        if width > 300:
            wide += 1
            if "max-width: 100%" not in body:
                fail(f"{n}: {sel.strip()} is wider than 300 without max-width: 100%")
if wide < 3:
    fail(f"only {wide} panels wider than 300")
root_tokens, portrait_tokens = rule("Common.uss", ":root"), rule("Common.uss", ".narrow-hud")
bar, portrait_bar = rule("Hud.uss", ".hud-panel"), rule("Hud.uss", ".narrow-hud .hud-panel")
if "flex-direction: column" not in portrait_bar:
    fail("the portrait HUD is not a column")
gutter = px(root_tokens, "--sp-2")
if px(bar, "height") + gutter != px(root_tokens, "--hud-height"):
    fail("--hud-height must match the HUD height plus the sheet gutter")
if px(portrait_bar, "height") + gutter != px(portrait_tokens, "--hud-height"):
    fail("the narrow --hud-height must match the narrow HUD height plus the sheet gutter")
if "margin-bottom: var(--dock-lift)" not in rule("Common.uss", ".portrait .action-bar"):
    fail("the portrait action bar does not sit above the dock")
if px(root_tokens, "--dock-lift") != px(root_tokens, "--touch") + px(root_tokens, "--sp-2"):
    fail("--dock-lift is not the touch target and one gap")
if ("justify-content: flex-start" not in rule("Toasts.uss", ".toast-root")
        or "margin-top: var(--sp-2)" not in rule("Toasts.uss", ".toast-list")):
    fail("notices must start at the top, clear of the dock and actions")

# Layout tests: every element the views look up, with its type, and the hidden classes ---------------------------------------------------
TYPE = {"Label": "Label", "Button": "Button", "ScrollView": "ScrollView", "VisualElement": None}
elements = {}
for n in files(".uxml"):
    for kind, attrs in re.findall(r"<ui:(\w+)\b([^>]*)>", layout(n)):
        name = re.search(r'name="([^"]+)"', attrs)
        if name:
            elements[name.group(1)] = (kind, attrs, n)
looked_up = set()
for dirpath, _, names in os.walk(CODE):
    for fn in names:
        if fn.endswith(".cs"):
            with open(os.path.join(dirpath, fn), encoding="utf-8") as f:
                code = f.read()
            for kind, name in re.findall(r'Q<(\w+)>\("([a-z0-9-]+)"\)', code):
                looked_up.add((kind, name))
            for name in re.findall(r'const string \w+Name = "([a-z0-9]+-[a-z0-9-]+)"', code):
                looked_up.add(("VisualElement", name))
for kind, name in sorted(looked_up):
    if name not in elements:
        fail(f"the views look up {name}, which no layout has")
    elif kind in ("Label", "Button", "ScrollView") and elements[name][0] != kind:
        fail(f"{name} must be a {kind}, it is a {elements[name][0]}")
for name, cls in (("build-panel", "hidden"), ("inspector-panel", "hidden"), ("orders-panel", "hidden"),
                  ("research-panel", "hidden"), ("welcome-scrim", "hidden"), ("reenergize-scrim", "hidden"),
                  ("placement-panel", "hidden"), ("road-bar", "hidden"), ("trip-bar", "hidden"), ("connection-banner", "hidden"),
                  ("connection-blocker", "hidden")):
    if name in elements and cls not in elements[name][1]:
        fail(f"{name} does not start hidden ({cls})")
for name in ("hud-root", "build-root", "inspector-root", "research-root", "welcome-root", "placement-root", "toast-root",
             "connection-root", "connection-status-root"):
    if name in elements and 'picking-mode="Ignore"' not in elements[name][1]:
        fail(f"{name} takes the pointer")
for n in ("Hud.uxml", "HudChip.uxml", "Toasts.uxml"):
    for tag in re.findall(r"<ui:\w+\b[^>]*>", layout(n)):
        research = n == "Hud.uxml" and tag.startswith("<ui:Button ") and 'name="hud-open-research"' in tag
        if not research and "picking-mode" not in tag and not tag.startswith(("<ui:UXML", "<ui:Template")):
            fail(f"{n}: an element of the HUD takes the pointer: {tag}")
# Both panes in each town register scroll vertically, including when stacked in portrait.
for screen, detail in [("BuildMenu", "build-cards"), ("Research", "research-scroll"), ("Orders", "orders-cards")]:
    for pane in ("ledger-index", detail):
        if re.search(rf'name="{pane}"[^>]*mode="Vertical"', read(screen + ".uxml")) is None:
            fail(f"{screen}: the {pane} pane must scroll vertically")
for n in files(".uss"):
    if re.search(r":(first|last|nth)-child|\bgap\s*:", no_comments(read(n))):
        fail(f"{n} uses a selector or property UI Toolkit does not have (:first-child, :last-child, :nth-child, gap)")
    # A sibling combinator (+ or ~) makes Unity drop the whole stylesheet (CR-0008-T3: the hidden inspector panel took the pointer).
    for selector in re.findall(r"(?:^|\})([^{}]+)\{", no_comments(read(n))):
        if re.search(r"[+~]", selector):
            fail(f"{n} uses a sibling combinator (+ or ~), which UI Toolkit does not have: {selector.strip()}")

print(f"{len(looked_up)} element names looked up by the views; {len(elements)} named elements in the layouts")
if problems:
    print("FAILED:\n  " + "\n  ".join(problems))
    sys.exit(1)
print("All UI rules pass.")
