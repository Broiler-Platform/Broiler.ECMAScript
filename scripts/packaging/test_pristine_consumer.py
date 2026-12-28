#!/usr/bin/env python3
"""Pack every packable project of the solution, restore the set into a clean consumer, and run it.

The consumer uses the libraries' contract types. The restore maps the Broiler.ECMAScript prefix to the
local feed alone, so a package that only nuget.org could supply fails it."""

from __future__ import annotations

import argparse
import html
import json
import os
import shutil
from pathlib import Path
import subprocess
import tempfile
import xml.etree.ElementTree as ET
import zipfile


REPOSITORY_ROOT = Path(__file__).resolve().parents[2]
SOLUTION = REPOSITORY_ROOT / "Broiler.ECMAScript.slnx"
PREFIX = "Broiler.ECMAScript."


def run(arguments: list[str], *, cwd: Path, env: dict[str, str] | None = None) -> None:
    print("+", " ".join(arguments), flush=True)
    subprocess.run(arguments, cwd=cwd, env=env, check=True)


def package_identity(package: Path) -> tuple[str, str]:
    with zipfile.ZipFile(package) as archive:
        nuspec_name = next(name for name in archive.namelist() if name.endswith(".nuspec"))
        nuspec = ET.fromstring(archive.read(nuspec_name))
    values = {
        element.tag.rsplit("}", 1)[-1]: element.text
        for element in nuspec.iter()
        if element.tag.rsplit("}", 1)[-1] in {"id", "version"}
    }
    package_id = values.get("id")
    version = values.get("version")
    if package_id is None or version is None:
        raise RuntimeError(f"Could not read package identity from {package}")
    return package_id, version


def evaluate(project: Path, configuration: str, version: str | None, *names: str) -> dict[str, str]:
    arguments = ["dotnet", "msbuild", str(project), "-nologo", f"-p:Configuration={configuration}"]
    if version:
        arguments += [f"-p:Version={version}", f"-p:PackageVersion={version}"]
    arguments += [f"-getProperty:{name}" for name in names]
    output = subprocess.run(arguments, cwd=REPOSITORY_ROOT, check=True, capture_output=True, text=True).stdout
    return json.loads(output)["Properties"]


def consume(arguments: argparse.Namespace) -> int:
    """Pack the set, restore it from a local feed alone, and run a consumer of its contract types."""
    projects = [REPOSITORY_ROOT / project.get("Path") for project in ET.parse(SOLUTION).iter("Project")]
    temporary = Path(tempfile.mkdtemp(prefix="broiler-pristine-shared-"))
    feed = temporary / "feed"
    consumer = temporary / "consumer"
    feed.mkdir()
    consumer.mkdir()
    try:
        packed: list[tuple[str, str]] = []
        for project in projects:
            properties = evaluate(project, arguments.configuration, arguments.version, "IsPackable", "PackageId", "PackageVersion")
            if properties["IsPackable"].lower() != "true":
                continue
            pack = ["dotnet", "pack", str(project), "-c", arguments.configuration, "-p:IncludeSymbols=false", "--output", str(feed)]
            if arguments.version:
                pack += [f"-p:Version={arguments.version}", f"-p:PackageVersion={arguments.version}"]
            run(pack, cwd=REPOSITORY_ROOT)
            packed.append((properties["PackageId"], properties["PackageVersion"]))
        if not packed:
            raise RuntimeError("Broiler.ECMAScript.slnx has no packable project")
        identities = {package_identity(path) for path in feed.glob("*.nupkg")}
        if identities != set(packed):
            raise RuntimeError(f"packed {sorted(identities)}, expected {sorted(packed)}")

        references = "\n".join(
            f'    <PackageReference Include="{html.escape(package_id)}" Version="[{html.escape(version)}]" />'
            for package_id, version in sorted(packed))
        (consumer / "Consumer.csproj").write_text(
            f"""<Project Sdk=\"Microsoft.NET.Sdk\">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
{references}
  </ItemGroup>
</Project>
""",
            encoding="utf-8",
        )
        (consumer / "Program.cs").write_text(
            """using System;
using Broiler.ECMAScript;

ulong charged = 0;
WorkCharge meter = units => charged += units;
meter(2);
var failure = new Failure(ResultStatus.Malformed, 3, "number.malformed-exponent");
var limit = new LengthLimit(8);
if (charged != 2 || failure.Position != 3 || !limit.Admits(8) || limit.Admits(9) || new DepthLimit(1).Admits(2))
    throw new InvalidOperationException("the contract types do not behave as documented");
Console.WriteLine("pristine-consumer: Broiler.ECMAScript contract types");
""",
            encoding="utf-8",
        )
        (temporary / "NuGet.Config").write_text(
            f"""<?xml version=\"1.0\" encoding=\"utf-8\"?>
<configuration>
  <packageSources>
    <clear />
    <add key=\"shared-local\" value=\"{html.escape(str(feed))}\" />
    <add key=\"nuget.org\" value=\"https://api.nuget.org/v3/index.json\" />
  </packageSources>
  <packageSourceMapping>
    <clear />
    <packageSource key=\"shared-local\"><package pattern=\"{PREFIX}*\" /></packageSource>
    <packageSource key=\"nuget.org\"><package pattern=\"*\" /></packageSource>
  </packageSourceMapping>
</configuration>
""",
            encoding="utf-8",
        )
        clean_environment = os.environ.copy()
        clean_environment["NUGET_PACKAGES"] = str(temporary / "packages")
        run(["dotnet", "restore", "--configfile", str(temporary / "NuGet.Config"), "--no-http-cache"], cwd=consumer, env=clean_environment)
        run(["dotnet", "run", "-c", "Release", "--no-restore"], cwd=consumer, env=clean_environment)
        print(f"Validated {', '.join(f'{i} {v}' for i, v in sorted(packed))} from a local feed in an isolated cache")
        return 0
    finally:
        if arguments.keep:
            print(f"Retained: {temporary}")
        else:
            shutil.rmtree(temporary, ignore_errors=True)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--configuration", default="Release")
    parser.add_argument("--version", help="The version to pack, for example 0.0.1-probe.1")
    parser.add_argument("--keep", action="store_true", help="Retain the temporary consumer directory")
    return consume(parser.parse_args())


if __name__ == "__main__":
    raise SystemExit(main())
