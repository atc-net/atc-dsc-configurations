# Changelog

## [1.7.0](https://github.com/atc-net/atc-dsc-configurations/compare/v1.6.0...v1.7.0) (2026-12-09)


### New features

* **cli:** use the shared NuGet update check, which shows a notice instead of updating the tool ([0ea358f](https://github.com/atc-net/atc-dsc-configurations/commit/0ea358f2ae5e4cf97bb557bb9794def8e7594408))


### Upgrades

* **deps:** update Atc.Console.Spectre to 4.1.0 ([b317ec0](https://github.com/atc-net/atc-dsc-configurations/commit/b317ec0ba7d34438a8e3e8798b26a6f28bec6d02))
* **deps:** update Atc.Console.Spectre to the newest version ([61bb7d5](https://github.com/atc-net/atc-dsc-configurations/commit/61bb7d559d89b3d07636fd1c0b9c920333df5db1))
* **deps:** update Microsoft.SourceLink.GitHub, which pulled in a vulnerable package ([d73b09d](https://github.com/atc-net/atc-dsc-configurations/commit/d73b09da9e0c470211bffd0ca5afa66028154873))
* **deps:** update the NuGet packages to the newest .NET 10 versions ([9e801df](https://github.com/atc-net/atc-dsc-configurations/commit/9e801df48696982e221889bde89243ce273f44c4))


### Bug fixes

* **cli:** apply --json writes only the JSON document ([4ee08f4](https://github.com/atc-net/atc-dsc-configurations/commit/4ee08f44172495f7d72dea4f59a4d2125b06380f))
* **cli:** exit with code 1 for invalid arguments ([4b95687](https://github.com/atc-net/atc-dsc-configurations/commit/4b956873b270cfca800575a3eecbf946281c5c7a))
* **cli:** list --json and test --json write only the JSON document ([7478c8c](https://github.com/atc-net/atc-dsc-configurations/commit/7478c8c1096797f76431b154a4b93d3cb5197c68))
* **cli:** print the version for -v and --version instead of starting the interactive UI ([a8be1b4](https://github.com/atc-net/atc-dsc-configurations/commit/a8be1b4fab19811c53d3b6e38b425f157fc514d9))
* **cli:** refuse options a command does not have ([49ac347](https://github.com/atc-net/atc-dsc-configurations/commit/49ac347b52ffce43e50525daf5d7b2c96522d4cc))
* **cli:** show --raw writes the YAML unchanged when the output is redirected ([b74701c](https://github.com/atc-net/atc-dsc-configurations/commit/b74701c0810e4e1ccb9633f1b8718c047efe590d))
* **tui:** open the help with ? in Windows Terminal ([a10f26a](https://github.com/atc-net/atc-dsc-configurations/commit/a10f26aa033804b1a3a711cf81d43813befd7237))

## [1.6.0](https://github.com/atc-net/atc-dsc-configurations/compare/v1.5.0...v1.6.0) (2026-05-01)


### Features

* **cli:** add NuGet update check with auto-update and --no-update-check flag ([fe1ebab](https://github.com/atc-net/atc-dsc-configurations/commit/fe1ebabaacd5e158d97efde91ed0772d3b115619))
* **cli:** replace text header with Braille ATC startup banner ([997db58](https://github.com/atc-net/atc-dsc-configurations/commit/997db58d3850ab402b7fb78a833f0860734accb8))

## [1.5.0](https://github.com/atc-net/atc-dsc-configurations/compare/v1.4.0...v1.5.0) (2026-04-03)


### Features

* add PowerShell module installation to base configuration ([63b5baf](https://github.com/atc-net/atc-dsc-configurations/commit/63b5baf3483768fd32ad872ae5c4e58482df1065))
* display npm, pip, and az extension manifests in TUI Extensions tab ([f40c4df](https://github.com/atc-net/atc-dsc-configurations/commit/f40c4dfcf1e44b74897ddd2325e9cc4e00120ec5))

## [1.4.0](https://github.com/atc-net/atc-dsc-configurations/compare/v1.3.0...v1.4.0) (2026-04-02)


### Features

* add new VS extensions to dotnet configuration ([3de98bb](https://github.com/atc-net/atc-dsc-configurations/commit/3de98bb913a0ebf602d37c8ed515db62ba22eb80))

## [1.3.0](https://github.com/atc-net/atc-dsc-configurations/compare/v1.2.0...v1.3.0) (2026-03-23)


### Features

* add Aspire DSC profile with VS Code extension ([82d36b9](https://github.com/atc-net/atc-dsc-configurations/commit/82d36b94e311c31eeec6638e03788f75fa6554c8))

## [1.2.0](https://github.com/atc-net/atc-dsc-configurations/compare/v1.1.2...v1.2.0) (2026-03-18)


### Features

* add centralized dark theme for TUI ([1bb71d0](https://github.com/atc-net/atc-dsc-configurations/commit/1bb71d09b4678fcaa4c42f555fbf774e1bc3c6b7))
* add execution history caching to ~/.atc-dsc/history.json ([0baff8f](https://github.com/atc-net/atc-dsc-configurations/commit/0baff8f0e0837c28b6d294ddc0a79a77cba0a269))
* add loading spinners with braille animation ([6cd0628](https://github.com/atc-net/atc-dsc-configurations/commit/6cd062885854cfe9ff9d165f0c72e53332990434))
* add queue sidebar to execution dialog for multi-profile runs ([5c3b881](https://github.com/atc-net/atc-dsc-configurations/commit/5c3b8818576ee17d3f4f144b7904b0c5a1b75cae))
* add resource type breakdown to Overview tab ([d073a87](https://github.com/atc-net/atc-dsc-configurations/commit/d073a87931539220800b082982a3eb7b7b742b9e))
* add top-level tab bar with Profiles, Execution Log, and Environment pages ([381ea2a](https://github.com/atc-net/atc-dsc-configurations/commit/381ea2ad844f923990c3b43e35ae745b8515180a))
* always-visible filter field and cleaner status bar ([27581b6](https://github.com/atc-net/atc-dsc-configurations/commit/27581b6bd06e2f38920e1e435634807916505b24))
* colored resource tree view with dependency visualization ([e6d1484](https://github.com/atc-net/atc-dsc-configurations/commit/e6d14846d92cfe4cb57c9e349257a971eb0b5e8c))
* show last test/apply result in Overview tab from history ([21cec9e](https://github.com/atc-net/atc-dsc-configurations/commit/21cec9e359ee2df585a87d4b773fc379005ced22))
* show WinGet package install status and versions in Resources tab ([7af5e51](https://github.com/atc-net/atc-dsc-configurations/commit/7af5e51a77d2df008be3d7fc716752f0445bb9ce))
* streamline profile list and widen details pane ([219a9a8](https://github.com/atc-net/atc-dsc-configurations/commit/219a9a8d3eb81c3d333b25182852252237de761f))


### Bug Fixes

* fix startup race condition causing "Collection was modified" error ([7c6154f](https://github.com/atc-net/atc-dsc-configurations/commit/7c6154f2249eb1d97767011dfcb73bb57575cae5))
* serve stale cache on network error and cache extension 404s ([5437d16](https://github.com/atc-net/atc-dsc-configurations/commit/5437d16a4ccf3a8340402604641150ce4635c75b))

## [1.1.2](https://github.com/atc-net/atc-dsc-configurations/compare/v1.1.1...v1.1.2) (2026-03-11)


### Bug Fixes

* suppress HttpMessageHandler cleanup log messages in TUI ([4fb8c57](https://github.com/atc-net/atc-dsc-configurations/commit/4fb8c57a38a986f41b078db5c421fdd2802d4501))

## [1.1.1](https://github.com/atc-net/atc-dsc-configurations/compare/v1.1.0...v1.1.1) (2026-02-10)


### Bug Fixes

* add missing versioning propertygroup for release-please ([318b337](https://github.com/atc-net/atc-dsc-configurations/commit/318b337387895e1988aca09a8d8592121be515af))

## [1.1.0](https://github.com/atc-net/atc-dsc-configurations/compare/v1.0.0...v1.1.0) (2026-02-10)


### Features

* add atc-dsc CLI/TUI tool and migrate configurations to DSC v3 ([bb5ebd7](https://github.com/atc-net/atc-dsc-configurations/commit/bb5ebd71f1d96f29303eeea132b57c86b7a9d5e4))
