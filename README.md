# Avatar Compressor

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![GitHub release](https://img.shields.io/github/v/release/limitex/avatar-compressor)](https://github.com/limitex/avatar-compressor/releases/latest)
[![GitHub Downloads (latest)](https://img.shields.io/github/downloads/limitex/avatar-compressor/latest/total?label=downloads%40latest)](https://github.com/limitex/avatar-compressor/releases/latest)
[![GitHub Downloads (total)](https://img.shields.io/github/downloads/limitex/avatar-compressor/total?label=downloads%40total)](https://github.com/limitex/avatar-compressor/releases)
[![GitHub Actions](https://img.shields.io/github/actions/workflow/status/limitex/avatar-compressor/gameci.yml?label=tests)](https://github.com/limitex/avatar-compressor/actions)

A non-destructive avatar optimization utility for VRChat. Create lightweight avatars that more players can see.

## Features

### Texture Compressor

Analyzes each texture on the avatar and compresses it according to how much detail it has.

- Textures with more detail are downscaled less, and simple ones are downscaled more.
- Detail is measured with the Fast, High Accuracy, Perceptual, or Combined strategy.
- Five built-in presets range from High Quality to Maximum. Your own settings can be saved as a custom preset and shared.
- Normal maps are analyzed by how their vectors vary, and emission maps get a small score boost so they are downscaled less.
- PC builds use DXT or BC formats and Quest builds use ASTC. Complex textures can use BC7 or ASTC 4x4.
- The inspector preview estimates VRAM use before you build.
- A texture shared by several materials is processed once.

## Requirements

- Unity 2022.3.22f1, the version VRChat specifies
- VRChat SDK Avatars 3.10.0 or later
- NDMF 1.10.0 or later

## Installation

### Via ALCOM (Recommended)

1. Open [ALCOM](https://vrc-get.anatawa12.com/alcom/)
2. Add the repository: `https://vpm.limitex.dev/`
3. Add **Avatar Compressor** to your project

### Via VRChat Creator Companion

1. Open VRChat Creator Companion
2. Add the repository: `https://vpm.limitex.dev/`
3. Add **Avatar Compressor** to your project

### Manual Installation

Download the latest release from [GitHub Releases](https://github.com/limitex/avatar-compressor/releases) and import the `.zip` file into your Unity project.

## Usage

Add optimization components to your avatar's root GameObject, configure settings, and build your avatar. All optimizations are applied automatically at build time via NDMF.

## Recommended

We recommend using LAC together with [Avatar Optimizer (AAO)](https://vpm.anatawa12.com/avatar-optimizer/), which merges meshes, removes unneeded bones, and more. In the build, LAC runs before Avatar Optimizer.

## License

[MIT License](LICENSE)

## Author

[Limitex](https://github.com/limitex)
