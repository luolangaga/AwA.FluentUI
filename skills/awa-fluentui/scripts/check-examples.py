import re
import subprocess
import tempfile
from pathlib import Path

skill = Path(__file__).resolve().parents[1]
root = skill.parents[1]
refs = skill / "references"

PACKAGE_VERSION = "0.1.0-preview.3"
AWAUI_VERSION = "0.2.22"
NUGET_SOURCE = "https://api.nuget.org/v3/index.json"
SKILL_REPO_URL = "https://github.com/luolangaga/AwA.FluentUI/tree/main/skills/awa-fluentui"
SKILL_INSTALL_PROMPT = "请从这个 GitHub 仓库为我安装 Agent Skill：https://github.com/luolangaga/AwA.FluentUI/tree/main/skills/awa-fluentui 。把整个 awa-fluentui 文件夹（包含 SKILL.md、references/ 和 scripts/）放到你的 Skills 目录，目录名保留 awa-fluentui；安装完成后告诉我。"


def snippets(name, lang="csharp"):
    text = (refs / name).read_text(encoding="utf-8").replace("\r\n", "\n")
    return [block.strip("\n") for block in re.findall(r"```" + re.escape(lang) + r"\n(.*?)\n```", text, re.S)]


def require(condition, message):
    if not condition:
        raise SystemExit(message)


# The skill homepage, Gallery Quick Start and docs must describe the same installation path.
skill_text = (skill / "SKILL.md").read_text(encoding="utf-8")
for token in [
    "$awa-fluentui", "skills/awa-fluentui", "Luolan.AwA.FluentUI", PACKAGE_VERSION,
    "AwAUI.Desktop", "AwAUI.Desktop.Windows", "AwAUI.Desktop.macOS", "AwAUI.Desktop.Linux",
    "AwAUI.Browser", "AwAUI.Markup", AWAUI_VERSION, "UseFluentUI()", ".awaui", "Component.Build()",
    "references/first-window.md", "references/controls.md", "references/windows.md",
    "references/api-catalog.md", "references/catalog-maintenance.md",
    SKILL_REPO_URL, SKILL_INSTALL_PROMPT,
]:
    require(token in skill_text, f"SKILL.md is missing: {token}")
for reference in ["first-window.md", "controls.md", "windows.md", "api-catalog.md", "catalog-maintenance.md"]:
    require((refs / reference).is_file(), f"Missing reference: {reference}")

gallery_text = (root / "samples/AwA.FluentUI.Gallery/Shell/GalleryQuickStart.cs").read_text(encoding="utf-8")
for token in [
    "skills/awa-fluentui", "$awa-fluentui", "Luolan.AwA.FluentUI --version 0.1.0-preview.3",
    "AwAUI.Desktop --version 0.2.22", "AwAUI.Desktop.Windows --version 0.2.22",
    "AwAUI.Markup --version 0.2.22", "NotificationPreferences.awaui", "QuickStartSource.CardMarkup",
    NUGET_SOURCE, "ConfigureHost(host => host.UseFluentUI())",
    "复制安装提示词", SKILL_REPO_URL, SKILL_INSTALL_PROMPT,
]:
    require(token in gallery_text, f"Gallery Quick Start is missing: {token}")

docs_text = (root / "docs/getting-started.md").read_text(encoding="utf-8")
for token in [SKILL_REPO_URL, SKILL_INSTALL_PROMPT, "$awa-fluentui",
              "AwAUI.Markup", ".awaui", "NotificationPreferences.awaui"]:
    require(token in docs_text, f"docs/getting-started.md is missing: {token}")

first_window_text = (refs / "first-window.md").read_text(encoding="utf-8")
for token in ["AwAUI.Markup", "--version 0.2.22", ".awaui"]:
    require(token in first_window_text, f"first-window.md is missing: {token}")

# The task example must stay byte-for-byte aligned with the Gallery's embedded samples and docs links.
first_window = snippets("first-window.md")
first_window_markup = snippets("first-window.md", "razor")
require(len(first_window) >= 2, "first-window.md must contain Program.cs and NotificationPreferences.cs")
require(len(first_window_markup) >= 1, "first-window.md must contain NotificationPreferences.awaui")
sample_program = (root / "samples/AwA.FluentUI.QuickStart/Program.cs").read_text(encoding="utf-8").strip()
sample_card = (root / "samples/AwA.FluentUI.QuickStart/NotificationPreferences.cs").read_text(encoding="utf-8").strip()
sample_markup = (root / "samples/AwA.FluentUI.QuickStart/NotificationPreferences.awaui").read_text(encoding="utf-8").strip()
require(first_window[0] == sample_program, "first-window.md Program.cs differs from the Gallery sample")
require(first_window[1] == sample_card, "first-window.md NotificationPreferences.cs differs from the Gallery sample")
require(first_window_markup[0] == sample_markup, "first-window.md NotificationPreferences.awaui differs from the Gallery sample")


def csproj(output_type, markup=False):
    no_warn = "    <NoWarn>CS8321</NoWarn>\n" if output_type == "Library" else ""
    markup_ref = (
        f'    <PackageReference Include="AwAUI.Markup" Version="{AWAUI_VERSION}" />\n'
        if markup else ""
    )
    return f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>{output_type}</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
{no_warn}  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Luolan.AwA.FluentUI" Version="{PACKAGE_VERSION}" />
    <PackageReference Include="AwAUI.Desktop" Version="{AWAUI_VERSION}" />
    <PackageReference Include="AwAUI.Desktop.Windows" Version="{AWAUI_VERSION}" />
{markup_ref}  </ItemGroup>
</Project>
"""


def build(directory, name, output_type, markup=False):
    project = directory / f"{name}.csproj"
    project.write_text(csproj(output_type, markup), encoding="utf-8")
    subprocess.run(["dotnet", "restore", str(project), "--source", NUGET_SOURCE, "--nologo"],
                   cwd=directory, check=True)
    subprocess.run(["dotnet", "build", str(project), "-c", "Release", "--no-restore", "--nologo"],
                   cwd=directory, check=True)


def write_fragment(directory, index, code):
    usings, body = [], []
    for line in code.splitlines():
        stripped = line.strip()
        if stripped.startswith("using ") and stripped.endswith(";"):
            if stripped not in usings:
                usings.append(stripped)
        else:
            body.append(line)
    wrapped = "\n".join(usings) + "\n\nstatic class Fragment" + str(index) + "\n{\n    public static void Run()\n    {\n"
    wrapped += "\n".join(("        " + line) if line.strip() else "" for line in body)
    wrapped += "\n    }\n}\n"
    (directory / f"Fragment{index}.cs").write_text(wrapped, encoding="utf-8")


with tempfile.TemporaryDirectory(prefix="awa-skill-smoke-") as directory:
    base = Path(directory)

    first = base / "FirstWindow"
    first.mkdir()
    (first / "Program.cs").write_text(first_window[0] + "\n", encoding="utf-8")
    (first / "NotificationPreferences.cs").write_text(first_window[1] + "\n", encoding="utf-8")
    build(first, "FirstWindow", "Exe")

    first_markup = base / "FirstWindowMarkup"
    first_markup.mkdir()
    (first_markup / "Program.cs").write_text(first_window[0] + "\n", encoding="utf-8")
    (first_markup / "NotificationPreferences.awaui").write_text(first_window_markup[0] + "\n", encoding="utf-8")
    build(first_markup, "FirstWindowMarkup", "Exe", markup=True)

    chrome_blocks = snippets("windows.md")
    require(len(chrome_blocks) >= 2, "windows.md must contain the custom chrome program and task snippets")
    chrome = base / "Chrome"
    chrome.mkdir()
    (chrome / "Program.cs").write_text(chrome_blocks[0] + "\n", encoding="utf-8")
    build(chrome, "Chrome", "Exe")

    fragments = base / "Fragments"
    fragments.mkdir()
    index = 0
    for block in snippets("controls.md") + chrome_blocks[1:]:
        write_fragment(fragments, index, block)
        index += 1
    require(index > 0, "No C# fragments found in references")
    build(fragments, "Fragments", "Library")

    markup_fragments = base / "MarkupFragments"
    markup_fragments.mkdir()
    markup_index = 0
    for block in snippets("controls.md", "razor"):
        (markup_fragments / f"MarkupFragment{markup_index}.awaui").write_text(block + "\n", encoding="utf-8")
        markup_index += 1
    require(markup_index > 0, "No .awaui fragments found in references")
    build(markup_fragments, "MarkupFragments", "Library", markup=True)

print(f"Skill docs verified: Gallery/Skill consistency + FirstWindow (C# and .awaui), Chrome, {index} C# fragments, "
      f"and {markup_index} .awaui fragments build against Luolan.AwA.FluentUI {PACKAGE_VERSION}, "
      f"AwAUI {AWAUI_VERSION}, and AwAUI.Markup {AWAUI_VERSION}.")