DockPanel Suite
===============

[![Join the chat at https://gitter.im/dockpanelsuite/dockpanelsuite](https://img.shields.io/gitter/room/dockpanelsuite/dockpanelsuite.svg?style=flat-square)](https://gitter.im/dockpanelsuite/dockpanelsuite?utm_source=badge&utm_medium=badge&utm_campaign=pr-badge&utm_content=badge)
[![NuGet Version](https://img.shields.io/nuget/v/DockPanelSuite.svg?style=flat-square)](https://www.nuget.org/packages/DockPanelSuite/)
[![Build status](https://img.shields.io/github/actions/workflow/status/dockpanelsuite/dockpanelsuite/main.yml?style=flat-square)](https://github.com/dockpanelsuite/dockpanelsuite/actions?query=workflow%3ACI)

> **This project is looking for new maintainers. Please read [this](https://github.com/dockpanelsuite/dockpanelsuite/issues/663) for more information.**

DockPanel Suite - The Visual Studio inspired docking library for .NET WinForms

For more details, check out [http://dockpanelsuite.com](http://dockpanelsuite.com).

Visual Studio 2022 / .NET 10 SDK (or Visual Studio 2019+) is recommended to compile the code base.

## Documentation & Cookbook

* [Core Architecture Overview](./docs/architecture.md) — `DockPanel`, `DockWindow`, `DockPane`, `FloatWindow`, and `DockContent` lifecycle (`#716`)
* [Side-by-Side & Nested Docking](./docs/side-by-side-docking.md) — programmatic split panes, `DockAlignment`, and tab insertion (`#697`)
* [Startup XML Layout Persistence](./docs/xml-layout-persistence.md) — saving/restoring layouts, fallback defaults, and `DeserializeDockContent` (`#700`)
* [Client Area & Visibility Checks](./docs/client-area-and-visibility.md) — working with `DocumentWindowBounds`, VS 2015 tab padding, and checking content visibility (`#701`, `#710`, `#665`)

> **If you look for alternative options, use a search engine to learn more about better components like Krypton Docking.**
