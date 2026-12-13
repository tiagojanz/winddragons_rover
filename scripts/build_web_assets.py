#!/usr/bin/env python3
"""
build_web_assets.py
Generates clean, modern, modular HTML, CSS, and JS files in data/www/
and synchronizes them to the ESP32-C6 MicroSD card via HTTP upload.
"""

import os
import sys
import json
import urllib.request
import urllib.parse
from pathlib import Path

BASE_DIR = Path(__file__).resolve().parent.parent
WWW_DIR = BASE_DIR / "data" / "www"
WWW_DIR.mkdir(parents=True, exist_ok=True)

def _read_header_version(header_name, define_key, fallback="2.1.0"):
    hpath = BASE_DIR / "include" / header_name
    if hpath.is_file():
        with open(hpath, "r", encoding="utf-8") as f:
            for line in f:
                if f"#define {define_key}" in line:
                    parts = line.split('"')
                    if len(parts) >= 2:
                        return parts[1].lstrip("v")
    return fallback

ROVER_VER_RAW = _read_header_version("rover_version.h", "ROVER_VERSION_STR", "2.1.0")
ROVER_VER_STR = f"v{ROVER_VER_RAW}"
BASE_VER_RAW = _read_header_version("base_version.h", "BASE_FIRMWARE_VERSION_STR", "2.1.0")
BASE_VER_STR = f"v{BASE_VER_RAW}"

# ----------------------------------------------------------------------
# 1. STYLE.CSS
# ----------------------------------------------------------------------
STYLE_CSS = """/* WindDragons Rover - Modern Marine UI System (Dual Dark & Light Theme) */
:root {
  color-scheme: dark;
  interpolate-size: allow-keywords;
  --bg: #0b1329;
  --bg-subtle: #0f172a;
  --card: #16203c;
  --card-border: #233258;
  --card-hover: #1e2c52;
  --primary: #06b6d4;
  --primary-hover: #0891b2;
  --primary-rgb: 6, 182, 212;
  --text: #f8fafc;
  --text-muted: #94a3b8;
  --muted: #94a3b8;
  --green: #10b981;
  --yellow: #f59e0b;
  --red: #ef4444;

  --navbar-bg: linear-gradient(135deg, #0e1a38, #162348);
  --navbar-border: #233258;
  --navbar-shadow: 0 4px 14px rgba(0, 0, 0, 0.35);
  --nav-links-bg: rgba(0, 0, 0, 0.25);
  --nav-item-color: #94a3b8;
  --nav-item-hover-bg: rgba(255, 255, 255, 0.06);
  --nav-item-hover-color: #f8fafc;
  --nav-item-active-bg: var(--primary);
  --nav-item-active-color: #0f172a;

  --stat-box-bg: rgba(0, 0, 0, 0.2);
  --stat-box-border: rgba(255, 255, 255, 0.05);

  --input-bg: #0f172a;
  --input-border: #233258;
  --input-text: #ffffff;

  --btn-secondary-bg: #334155;
  --btn-secondary-hover: #475569;
  --btn-secondary-color: #ffffff;

  --table-border: #233258;
  --table-hover: rgba(255, 255, 255, 0.03);

  --badge-ap-bg: #78350f;
  --badge-ap-color: #fde68a;
  --badge-ap-border: #b45309;

  --badge-sta-bg: #064e3b;
  --badge-sta-color: #a7f3d0;
  --badge-sta-border: #059669;

  --badge-ver-bg: rgba(6, 182, 212, 0.12);
  --badge-ver-border: rgba(6, 182, 212, 0.3);
  --badge-ver-color: var(--primary);

  --badge-station-bg: rgba(2, 132, 199, 0.2);
  --badge-station-border: rgba(56, 189, 248, 0.3);
  --badge-station-color: #38bdf8;

  --card-shadow: 0 10px 15px -3px rgba(0, 0, 0, 0.3);
  --modal-overlay: rgba(0, 0, 0, 0.75);
}

[data-theme="light"] {
  color-scheme: light;
  --bg: #f8fafc;
  --bg-subtle: #f1f5f9;
  --card: #ffffff;
  --card-border: #cbd5e1;
  --card-hover: #f1f5f9;
  --primary: #0284c7;
  --primary-hover: #0369a1;
  --primary-rgb: 2, 132, 199;
  --text: #0f172a;
  --text-muted: #64748b;
  --muted: #64748b;
  --green: #059669;
  --yellow: #d97706;
  --red: #dc2626;

  --navbar-bg: linear-gradient(135deg, #ffffff, #f1f5f9);
  --navbar-border: #cbd5e1;
  --navbar-shadow: 0 2px 10px rgba(0, 0, 0, 0.07);
  --nav-links-bg: #e2e8f0;
  --nav-item-color: #475569;
  --nav-item-hover-bg: rgba(2, 132, 199, 0.1);
  --nav-item-hover-color: #0f172a;
  --nav-item-active-bg: var(--primary);
  --nav-item-active-color: #ffffff;

  --stat-box-bg: #f8fafc;
  --stat-box-border: #e2e8f0;

  --input-bg: #ffffff;
  --input-border: #cbd5e1;
  --input-text: #0f172a;

  --btn-secondary-bg: #e2e8f0;
  --btn-secondary-hover: #cbd5e1;
  --btn-secondary-color: #1e293b;

  --table-border: #e2e8f0;
  --table-hover: rgba(2, 132, 199, 0.05);

  --badge-ap-bg: #fef3c7;
  --badge-ap-color: #92400e;
  --badge-ap-border: #fcd34d;

  --badge-sta-bg: #d1fae5;
  --badge-sta-color: #065f46;
  --badge-sta-border: #a7f3d0;

  --badge-ver-bg: rgba(2, 132, 199, 0.1);
  --badge-ver-border: rgba(2, 132, 199, 0.25);
  --badge-ver-color: var(--primary);

  --badge-station-bg: rgba(2, 132, 199, 0.12);
  --badge-station-border: rgba(2, 132, 199, 0.3);
  --badge-station-color: #0284c7;

  --card-shadow: 0 4px 12px rgba(0, 0, 0, 0.06);
  --modal-overlay: rgba(15, 23, 42, 0.45);
}

* {
  box-sizing: border-box;
  margin: 0;
  padding: 0;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
}

body {
  background: var(--bg);
  color: var(--text);
  padding-bottom: 40px;
  line-height: 1.5;
  min-height: 100vh;
  transition: background 0.25s ease, color 0.25s ease;
}

/* Navbar */
.navbar {
  background: var(--navbar-bg);
  border-bottom: 1px solid var(--navbar-border);
  padding: 10px 20px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 12px;
  position: sticky;
  top: 0;
  z-index: 100;
  box-shadow: var(--navbar-shadow);
  transition: background 0.25s ease, border-color 0.25s ease;
}

/* Brand & Logotipo Oficial */
.brand {
  font-size: 1.25rem;
  font-weight: 700;
  color: var(--text);
  display: flex;
  align-items: center;
  gap: 10px;
  text-decoration: none;
  white-space: nowrap;
  user-select: none;
}

.brand-logo {
  height: 36px;
  width: auto;
  max-width: 40px;
  object-fit: contain;
  vertical-align: middle;
  filter: drop-shadow(0 2px 4px rgba(0,0,0,0.25));
  transition: transform 0.25s ease;
}

.brand:hover .brand-logo {
  transform: scale(1.08) rotate(-2deg);
}

.brand span {
  color: var(--text);
}

.brand span.brand-sub, .brand #navRoverId {
  color: var(--primary);
  font-weight: 800;
}

/* Visibilidade do Logotipo Consoante o Tema */
:root:not([data-theme="light"]) .brand-logo.logo-light {
  display: none !important;
}
:root:not([data-theme="light"]) .brand-logo.logo-dark {
  display: inline-block !important;
}

[data-theme="light"] .brand-logo.logo-light {
  display: inline-block !important;
}
[data-theme="light"] .brand-logo.logo-dark {
  display: none !important;
}

/* Contentor de Ações e Badges da Navbar */
.nav-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

/* Botão Alternador de Tema (Light / Dark) */
.theme-toggle {
  background: var(--stat-box-bg);
  border: 1px solid var(--card-border);
  color: var(--text);
  width: 36px;
  height: 36px;
  border-radius: 999px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: all 0.25s ease;
  position: relative;
  overflow: hidden;
  padding: 0;
  box-shadow: 0 2px 6px rgba(0,0,0,0.15);
  flex-shrink: 0;
}

.theme-toggle:hover {
  border-color: var(--primary);
  color: var(--primary);
  transform: scale(1.08);
}

.theme-toggle .icon-sun,
.theme-toggle .icon-moon {
  font-size: 1.05rem;
  transition: transform 0.3s cubic-bezier(0.4, 0, 0.2, 1), opacity 0.3s ease;
  position: absolute;
}

/* No tema escuro: mostra o sol âmbar brilhante (clique para alternar para tema claro) */
:root:not([data-theme="light"]) .theme-toggle .icon-sun {
  opacity: 1;
  transform: scale(1) rotate(0deg);
  color: #fbbf24;
}
:root:not([data-theme="light"]) .theme-toggle .icon-moon {
  opacity: 0;
  transform: scale(0.4) rotate(-90deg);
}

/* No tema claro: mostra a lua azul celeste (clique para alternar para tema escuro) */
[data-theme="light"] .theme-toggle .icon-sun {
  opacity: 0;
  transform: scale(0.4) rotate(90deg);
}
[data-theme="light"] .theme-toggle .icon-moon {
  opacity: 1;
  transform: scale(1) rotate(0deg);
  color: #0284c7;
}

.badge {
  padding: 5px 12px;
  border-radius: 999px;
  font-size: 0.75rem;
  font-weight: 600;
  text-transform: uppercase;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  transition: background 0.25s ease, border-color 0.25s ease;
}

.badge-ap {
  background: var(--badge-ap-bg);
  color: var(--badge-ap-color);
  border: 1px solid var(--badge-ap-border);
}

.badge-sta {
  background: var(--badge-sta-bg);
  color: var(--badge-sta-color);
  border: 1px solid var(--badge-sta-border);
}

.badge-ver {
  background: var(--badge-ver-bg) !important;
  border: 1px solid var(--badge-ver-border) !important;
  color: var(--badge-ver-color) !important;
  text-decoration: none;
}

.badge-station {
  background: var(--badge-station-bg) !important;
  border: 1px solid var(--badge-station-border) !important;
  color: var(--badge-station-color) !important;
  font-family: monospace;
}

.nav-links {
  display: flex;
  gap: 6px;
  background: var(--nav-links-bg);
  padding: 4px;
  border-radius: 10px;
  border: 1px solid var(--card-border);
  overflow-x: auto;
  transition: background 0.25s ease, border-color 0.25s ease;
}

.nav-item {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 8px 14px;
  border-radius: 8px;
  color: var(--nav-item-color);
  text-decoration: none;
  font-size: 0.875rem;
  font-weight: 600;
  white-space: nowrap;
  transition: all 0.2s ease;
}

.nav-item:hover {
  color: var(--nav-item-hover-color);
  background: var(--nav-item-hover-bg);
}

.nav-item.active {
  background: var(--nav-item-active-bg);
  color: var(--nav-item-active-color);
}

/* Layout */
.container {
  max-width: 960px;
  margin: 24px auto;
  padding: 0 16px;
}

.card {
  background: var(--card);
  border: 1px solid var(--card-border);
  border-radius: 14px;
  padding: 20px;
  margin-bottom: 20px;
  box-shadow: var(--card-shadow);
  transition: background 0.25s ease, border-color 0.25s ease, box-shadow 0.25s ease;
}

.card-title {
  font-size: 1.1rem;
  font-weight: 700;
  margin-bottom: 14px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  color: var(--text);
}

.grid-2 {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
  gap: 16px;
}

.grid-3 {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 14px;
}

.grid-4 {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
  gap: 12px;
}

.stat-box {
  background: var(--stat-box-bg);
  padding: 14px;
  border-radius: 10px;
  border: 1px solid var(--stat-box-border);
  transition: background 0.25s ease, border-color 0.25s ease;
}

.stat-label {
  font-size: 0.75rem;
  color: var(--muted);
  text-transform: uppercase;
  font-weight: 600;
}

.stat-value {
  font-size: 1.35rem;
  font-weight: 700;
  margin-top: 4px;
  color: var(--text);
}

/* Buttons */
.btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  padding: 10px 18px;
  border-radius: 8px;
  font-weight: 600;
  font-size: 0.875rem;
  cursor: pointer;
  border: none;
  transition: all 0.2s;
  text-decoration: none;
  gap: 6px;
}

.btn-primary {
  background: var(--primary);
  color: #ffffff;
}

:root:not([data-theme="light"]) .btn-primary {
  color: #0f172a;
}

.btn-primary:hover {
  background: var(--primary-hover);
}

.btn-danger {
  background: var(--red);
  color: #fff;
}

.btn-danger:hover {
  background: #dc2626;
}

.btn-secondary {
  background: var(--btn-secondary-bg);
  color: var(--btn-secondary-color);
}

.btn-secondary:hover {
  background: var(--btn-secondary-hover);
}

.btn-group {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
}

/* Tables */
table {
  width: 100%;
  border-collapse: collapse;
  margin-top: 10px;
}

th, td {
  padding: 10px 12px;
  text-align: left;
  border-bottom: 1px solid var(--table-border);
  font-size: 0.875rem;
}

th {
  color: var(--muted);
  font-weight: 600;
}

tr:hover td {
  background: var(--table-hover);
}

/* Inputs & Form Controls */
input, select, textarea {
  width: 100%;
  padding: 10px 12px;
  background: var(--input-bg);
  border: 1px solid var(--input-border);
  color: var(--input-text);
  border-radius: 8px;
  margin-top: 6px;
  font-size: 0.9rem;
  outline: none;
  transition: background 0.25s ease, border-color 0.2s ease, color 0.25s ease;
input:focus, select:focus, textarea:focus {
  border-color: var(--primary);
}

.form-group {
  margin-bottom: 14px;
}

.progress-bg {
  width: 100%;
  height: 16px;
  background: var(--bg-subtle);
  border-radius: 8px;
  overflow: hidden;
  margin-top: 8px;
}

.progress-bar {
  height: 100%;
  transition: width 0.3s ease;
}

.slider {
  width: 100%;
  -webkit-appearance: none;
  height: 10px;
  background: var(--bg-subtle);
  border-radius: 5px;
  outline: none;
  accent-color: var(--primary);
}

.slider:focus-visible {
  outline: 2px solid var(--primary);
  outline-offset: 4px;
}

.slider::-webkit-slider-thumb {
  -webkit-appearance: none;
  width: 24px;
  height: 24px;
  border-radius: 50%;
  background: var(--primary);
  cursor: pointer;
  box-shadow: 0 0 10px rgba(6, 182, 212, 0.5);
}

/* File Explorer Custom Styles */
.explorer-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(130px, 1fr));
  gap: 12px;
  margin-top: 16px;
}

.explorer-card {
  background: var(--stat-box-bg);
  border: 1px solid var(--card-border);
  border-radius: 10px;
  padding: 14px 10px;
  display: flex;
  flex-direction: column;
  align-items: center;
  text-align: center;
  cursor: pointer;
  transition: all 0.2s;
  position: relative;
}

.explorer-card:hover {
  background: rgba(6, 182, 212, 0.08);
  border-color: var(--primary);
  transform: translateY(-2px);
}

.explorer-card-icon {
  font-size: 2.2rem;
  margin-bottom: 8px;
}

.explorer-card-name {
  font-size: 0.85rem;
  font-weight: 600;
  word-break: break-all;
  max-width: 100%;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.explorer-card-size {
  font-size: 0.72rem;
  color: var(--muted);
  margin-top: 4px;
}

.explorer-card-actions {
  display: flex;
  gap: 4px;
  margin-top: 8px;
}

.explorer-card-actions button {
  background: var(--btn-secondary-bg);
  border: none;
  color: var(--btn-secondary-color);
  border-radius: 4px;
  padding: 4px 6px;
  font-size: 0.75rem;
  cursor: pointer;
  transition: all 0.2s;
}

.explorer-card-actions button:hover {
  background: var(--primary);
  color: #fff;
}

.breadcrumb-bar {
  display: flex;
  align-items: center;
  gap: 6px;
  background: var(--nav-links-bg);
  padding: 8px 12px;
  border-radius: 8px;
  border: 1px solid var(--card-border);
  overflow-x: auto;
  white-space: nowrap;
}

.breadcrumb-item {
  color: var(--muted);
  cursor: pointer;
  font-size: 0.85rem;
  display: inline-flex;
  align-items: center;
  gap: 4px;
}

.breadcrumb-item:hover {
  color: var(--primary);
}

.breadcrumb-sep {
  color: var(--card-border);
}

/* Modal */
.modal-overlay {
  display: none;
  position: fixed;
  inset: 0;
  background: var(--modal-overlay);
  backdrop-filter: blur(4px);
  z-index: 200;
  align-items: center;
  justify-content: center;
  padding: 16px;
}

.modal-card {
  background: var(--card);
  border: 1px solid var(--card-border);
  border-radius: 14px;
  max-width: 600px;
  width: 100%;
  padding: 24px;
  box-shadow: 0 20px 25px -5px rgba(0,0,0,0.5);
}

/* Toast */
#toast {
  position: fixed;
  bottom: 24px;
  right: 24px;
  padding: 12px 20px;
  border-radius: 8px;
  font-weight: 600;
  font-size: 0.875rem;
  display: none;
  z-index: 300;
  box-shadow: 0 10px 15px -3px rgba(0,0,0,0.4);
}

/* Compatibilidade do Tema Claro com blocos inline */
[data-theme="light"] div[style*="background:rgba(15,23,42"],
[data-theme="light"] div[style*="background: rgba(15, 23, 42"],
[data-theme="light"] div[style*="background:rgba(15, 23, 42"],
[data-theme="light"] div[style*="background: #090e1a"],
[data-theme="light"] div[style*="background:#090e1a"] {
  background: var(--stat-box-bg) !important;
  border-color: var(--card-border) !important;
}

[data-theme="light"] input[style*="background:rgba(15,23,42"],
[data-theme="light"] input[style*="background: #0f172a"],
[data-theme="light"] input[style*="background:#0f172a"],
[data-theme="light"] input[style*="background:#090e1a"],
[data-theme="light"] select[style*="background:#090e1a"],
[data-theme="light"] select[style*="background: #090e1a"] {
  background: var(--input-bg) !important;
  border-color: var(--input-border) !important;
  color: var(--input-text) !important;
}

[data-theme="light"] .rate-btn {
  background: #f1f5f9 !important;
  border-color: #cbd5e1 !important;
  color: #475569 !important;
}
[data-theme="light"] .rate-btn.active {
  background: rgba(2, 132, 199, 0.12) !important;
  border-color: var(--primary) !important;
  color: var(--primary) !important;
}
[data-theme="light"] .rate-btn .sub {
  color: #64748b !important;
}
[data-theme="light"] .rate-btn.active .sub {
  color: var(--primary) !important;
}

/* Font Awesome 6 Pro Solid (carregada do Cartão SD) */
@font-face {
  font-family: 'Font Awesome 6 Pro';
  src: url('/system/fonts/Font%20Awesome%206%20Pro-Solid-900.woff2') format('woff2'),
       url('/system/fonts/Font%20Awesome%206%20Pro-Solid-900.otf') format('opentype');
  font-weight: 900;
  font-style: normal;
  font-display: swap;
}

.fa, .fas, .fa-solid {
  font-family: 'Font Awesome 6 Pro' !important;
  font-weight: 900;
  font-style: normal;
  font-variant: normal;
  line-height: 1;
  text-rendering: auto;
  display: inline-block;
  vertical-align: -0.125em;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}

.btn i, .nav-item i, .brand i { pointer-events: none; }

.fa-robot:before { content: '\\f544'; }
.fa-wifi:before { content: '\\f1eb'; }
.fa-gear:before, .fa-cog:before { content: '\\f013'; }
.fa-folder:before { content: '\\f07b'; }
.fa-folder-open:before { content: '\\f07c'; }
.fa-folder-plus:before { content: '\\f65e'; }
.fa-location-dot:before, .fa-map-marker-alt:before { content: '\\f3c5'; }
.fa-battery-full:before { content: '\\f240'; }
.fa-battery-three-quarters:before { content: '\\f241'; }
.fa-battery-half:before { content: '\\f242'; }
.fa-battery-quarter:before { content: '\\f243'; }
.fa-battery-empty:before { content: '\\f244'; }
.fa-gamepad:before { content: '\\f11b'; }
.fa-floppy-disk:before, .fa-save:before { content: '\\f0c7'; }
.fa-sun:before { content: '\\f185'; }
.fa-moon:before { content: '\\f186'; }
.fa-cloud-sun:before { content: '\\f6c4'; }
.fa-bolt:before { content: '\\f0e7'; }
.fa-tower-broadcast:before, .fa-broadcast-tower:before { content: '\\f519'; }
.fa-eye:before { content: '\\f06e'; }
.fa-eye-slash:before { content: '\\f070'; }
.fa-rotate:before, .fa-sync:before { content: '\\f021'; }
.fa-arrow-right:before { content: '\\f061'; }
.fa-arrow-left:before { content: '\\f060'; }
.fa-arrow-up:before { content: '\\f062'; }
.fa-arrow-turn-up:before, .fa-level-up-alt:before { content: '\\f3bf'; }
.fa-circle-check:before { content: '\\f058'; }
.fa-circle-xmark:before { content: '\\f057'; }
.fa-circle:before { content: '\\f111'; }
.fa-star:before { content: '\\f005'; }
.fa-plug:before { content: '\\f1e6'; }
.fa-network-wired:before { content: '\\f6ff'; }
.fa-map:before { content: '\\f279'; }
.fa-compass:before { content: '\\f14e'; }
.fa-gauge-high:before, .fa-tachometer-alt:before { content: '\\f625'; }
.fa-anchor:before { content: '\\f13d'; }
.fa-stop:before { content: '\\f04d'; }
.fa-hand:before { content: '\\f256'; }
.fa-lock:before { content: '\\f023'; }
.fa-lock-open:before { content: '\\f3c1'; }
.fa-house:before, .fa-home:before { content: '\\f015'; }
.fa-bell:before { content: '\\f0f3'; }
.fa-triangle-exclamation:before { content: '\\f071'; }
.fa-trash-can:before, .fa-trash:before { content: '\\f2ed'; }
.fa-file:before { content: '\\f15b'; }
.fa-file-lines:before { content: '\\f15c'; }
.fa-file-pen:before { content: '\\f31c'; }
.fa-download:before { content: '\\f019'; }
.fa-upload:before { content: '\\f093'; }
.fa-cloud-arrow-up:before { content: '\\f0ee'; }
.fa-magnifying-glass:before, .fa-search:before { content: '\\f002'; }
.fa-microchip:before { content: '\\f2db'; }
.fa-sd-card:before { content: '\\f7c2'; }
.fa-signal:before { content: '\\f012'; }
.fa-satellite:before { content: '\\f7bf'; }
.fa-sliders:before { content: '\\f1de'; }
.fa-xmark:before { content: '\\f00d'; }
.fa-plus:before { content: '\\2b'; }
.fa-font:before { content: '\\f031'; }
.fa-file-code:before { content: '\\f1c9'; }
.fa-file-image:before { content: '\\f1c5'; }
.fa-file-zipper:before { content: '\\f1c6'; }
.fa-table-cells:before, .fa-th:before { content: '\\f00a'; }
.fa-list:before { content: '\\f03a'; }
.fa-copy:before { content: '\\f0c5'; }
.fa-filter:before { content: '\\f0b0'; }
.fa-flag-checkered:before { content: '\\f11e'; }
.fa-flag:before { content: '\\f024'; }
.fa-sailboat:before { content: '\\f445'; }
.fa-rocket:before { content: '\\f135'; }
.fa-box-archive:before { content: '\\f187'; }
.fa-hourglass-half:before { content: '\\f252'; }
.fa-satellite-dish:before { content: '\\f7c0'; }
.fa-terminal:before { content: '\\f120'; }
.fa-arrows-down-to-line:before { content: '\\e4b8'; }
.fa-lightbulb:before { content: '\\f0eb'; }
.fa-palette:before { content: '\\f53f'; }
.fa-power-off:before { content: '\\f011'; }
.fa-wand-magic-sparkles:before { content: '\\e2ca'; }
.fa-chevron-down:before { content: '\\f078'; }
.fa-chevron-up:before { content: '\\f077'; }
.fa-angles-down:before { content: '\\f103'; }
.fa-angles-up:before { content: '\\f102'; }
.fa-key:before { content: '\\f084'; }
.fa-pause:before { content: '\\f04c'; }
.fa-play:before { content: '\\f04b'; }

/* Collapsible Panels (Config Page) */
.cfg-collapse-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 10px;
  background: var(--card);
  border: 1px solid var(--card-border);
  border-radius: 12px;
  padding: 10px 16px;
  margin-bottom: 16px;
  box-shadow: var(--card-shadow);
}
.cfg-collapse-toolbar-info {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 0.85rem;
  font-weight: 600;
  color: var(--muted);
}
.cfg-collapse-toolbar-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.collapsible-card > .card-title {
  display: flex !important;
  align-items: center !important;
  justify-content: space-between !important;
  flex-wrap: nowrap !important;
  gap: 12px !important;
  cursor: pointer;
  user-select: none;
  transition: margin-bottom 0.2s ease;
}
.collapsible-card > .card-title > :first-child {
  flex: 1 1 auto;
  min-width: 0;
  line-height: 1.35;
}
.collapsible-card.is-collapsed {
  padding-top: 14px;
  padding-bottom: 14px;
}
.collapsible-card.is-collapsed > .card-title {
  margin-bottom: 0 !important;
}
.card-title-right {
  display: inline-flex !important;
  align-items: center !important;
  justify-content: flex-end !important;
  gap: 8px !important;
  flex-wrap: nowrap !important;
  flex-shrink: 0 !important;
  margin-left: auto !important;
}
@media (max-width: 640px) {
  .card-title-right {
    flex-wrap: wrap !important;
  }
}
.card-collapse-btn {
  width: 30px;
  height: 30px;
  border-radius: 8px;
  border: 1px solid var(--card-border);
  background: var(--stat-box-bg);
  color: var(--muted);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  padding: 0;
  flex-shrink: 0;
  margin-left: 2px;
  transition: background 0.2s ease, color 0.2s ease, border-color 0.2s ease;
}
.card-collapse-btn:hover,
.collapsible-card > .card-title:hover .card-collapse-btn {
  border-color: var(--primary);
  color: var(--primary);
  background: rgba(6, 182, 212, 0.12);
}
.card-collapse-btn:focus-visible {
  outline: 2px solid var(--primary);
  outline-offset: 2px;
}
.card-collapse-icon {
  font-size: 0.82rem;
  transition: transform 0.25s ease;
  pointer-events: none;
}
.collapsible-card.is-collapsed .card-collapse-icon {
  transform: rotate(-90deg);
}
.collapsible-card-body {
  block-size: auto;
  overflow: hidden;
  transition: block-size 0.25s ease-out;
}
.collapsible-card.is-collapsed > .collapsible-card-body {
  block-size: 0;
}
.collapsible-card-inner {
  padding-top: 2px;
}
@media (prefers-reduced-motion: reduce) {
  .collapsible-card > .card-title,
  .card-collapse-btn,
  .card-collapse-icon,
  .collapsible-card-body {
    transition: none !important;
  }
}

/* Toggle Switch Component */
.switch {
  position: relative;
  display: inline-block;
  width: 44px;
  height: 24px;
  vertical-align: middle;
}
.switch input {
  opacity: 0;
  width: 0;
  height: 0;
}
.slider-toggle {
  position: absolute;
  cursor: pointer;
  top: 0; left: 0; right: 0; bottom: 0;
  background-color: #334155;
  transition: .3s;
  border-radius: 24px;
}
.slider-toggle:before {
  position: absolute;
  content: "";
  height: 18px;
  width: 18px;
  left: 3px;
  bottom: 3px;
  background-color: white;
  transition: .3s;
  border-radius: 50%;
}
input:checked + .slider-toggle {
  background-color: var(--primary);
}
input:checked + .slider-toggle:before {
  transform: translateX(20px);
}

/* Mobile Responsiveness Helpers */
@media (max-width: 640px) {
  .badge-hide-mobile {
    display: none !important;
  }
  .navbar {
    padding: 8px 10px;
    gap: 6px;
  }
  .nav-links {
    max-width: 100%;
    overflow-x: auto;
    -webkit-overflow-scrolling: touch;
  }
}
"""

# ----------------------------------------------------------------------
# 2. APP.JS
# ----------------------------------------------------------------------
APP_JS = """/* WindDragons Rover - Shared Client Logic */
function showToast(msg, isError = false) {
  let t = document.getElementById('toast');
  if (!t) {
    t = document.createElement('div');
    t.id = 'toast';
    document.body.appendChild(t);
  }
  t.innerText = msg;
  t.style.background = isError ? '#ef4444' : '#10b981';
  t.style.color = '#fff';
  t.style.display = 'block';
  setTimeout(() => { t.style.display = 'none'; }, 3500);
}

function formatBytes(bytes) {
  if (bytes === 0) return '0 B';
  const k = 1024;
  const sizes = ['B', 'KB', 'MB', 'GB'];
  const i = Math.floor(Math.log(bytes) / Math.log(k));
  return parseFloat((bytes / Math.pow(k, i)).toFixed(1)) + ' ' + sizes[i];
}

// Background status poller for updating navbar badges
function pollGlobalStatus() {
  if (window.otaInProgress) return;
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      const badge = document.getElementById('navWifiBadge');
      if (badge && data.wifi) {
        if (data.wifi.is_ap) {
          badge.className = 'badge badge-ap';
          badge.innerHTML = '<i class="fa-solid fa-tower-broadcast"></i> AP: ' + data.wifi.ssid;
        } else {
          badge.className = 'badge badge-sta';
          badge.innerHTML = '<i class="fa-solid fa-wifi"></i> ' + data.wifi.ip + ' (' + data.wifi.rssi + ' dBm)';
        }
      }
      const stationSpan = document.getElementById('navStationId');
      if (stationSpan && (data.station_id || data.mac_address)) {
        stationSpan.innerText = data.station_id || data.mac_address;
      }
      const baseMacEl = document.getElementById('baseMacVal');
      if (baseMacEl && (data.station_id || data.mac_address)) {
        baseMacEl.innerText = data.station_id || data.mac_address;
      }
      const roverMac = data.mac_address || (data.wifi && data.wifi.mac);
      const cfgMacInp = document.getElementById('cfg_mac');
      if (cfgMacInp && roverMac && (!cfgMacInp.value || cfgMacInp.value.startsWith('--'))) {
        cfgMacInp.value = roverMac;
      }
      const baseNameEl = document.getElementById('baseStationName');
      if (baseNameEl && data.station_name) {
        baseNameEl.innerText = data.station_name;
      }
      const roverSpan = document.getElementById('navRoverId');
      if (roverSpan && data.rover_id) {
        roverSpan.innerText = 'Rover-' + data.rover_id;
      }
      const opBadge = document.getElementById('navOpStateBadge');
      const opText = document.getElementById('navOpStateText');
      if (opText && data.operation_state) {
        opText.innerText = data.operation_state;
        const colors = {
          'STORAGE': '#64748b',
          'WAITING_ROVERS': '#f59e0b',
          'WAITING ROVERS': '#f59e0b',
          'IDLE': '#06b6d4',
          'GO': '#10b981'
        };
        if (opBadge) {
          opBadge.style.background = colors[data.operation_state] || '#64748b';
        }
      }
      if (data.version) {
        const laf = data.version.lafvin || 'v2.1.0';
        const c6 = data.version.c6 || '--';
        const bun = data.version.bundle || 'v2.1.0';

        const navLaf = document.getElementById('navLafvinVer');
        if (navLaf) navLaf.innerText = 'Lafvin ' + laf;
        const navC6 = document.getElementById('navC6Ver');
        if (navC6) {
          navC6.innerText = 'C6 ' + c6;
          navC6.style.color = (c6 !== '--' && !c6.includes('detetar')) ? 'var(--yellow)' : 'var(--muted)';
        }

        const footLaf = document.getElementById('footerLafvinVer');
        if (footLaf) footLaf.innerText = laf;
        const footC6 = document.getElementById('footerC6Ver');
        if (footC6) footC6.innerText = c6;
        const footBun = document.getElementById('footerBundleVer');
        if (footBun) footBun.innerText = bun;

        const mainLaf = document.getElementById('mainLafvinVer');
        if (mainLaf) mainLaf.innerText = laf;
        const mainC6 = document.getElementById('mainC6Ver');
        if (mainC6) {
          mainC6.innerText = c6;
          mainC6.style.color = (c6 !== '--' && !c6.includes('detetar')) ? 'var(--yellow)' : 'var(--muted)';
        }

        const cfgLaf = document.getElementById('fwLafvinVer');
        if (cfgLaf) cfgLaf.innerText = laf;
        const cfgC6 = document.getElementById('fwC6Ver');
        if (cfgC6) {
          cfgC6.innerText = c6;
          cfgC6.style.color = (c6 !== '--' && !c6.includes('detetar')) ? 'var(--yellow)' : 'var(--muted)';
        }
      }
    })
    .catch(() => {});
}

// --- GESTÃO DE TEMA CLARO / ESCURO (LIGHT / DARK) ---
function initTheme() {
  const saved = localStorage.getItem('wd_theme');
  const prefersDark = window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
  const theme = saved ? saved : (prefersDark ? 'dark' : 'dark');
  setTheme(theme, false);
}

function setTheme(theme, save = true) {
  document.documentElement.setAttribute('data-theme', theme);
  if (save) {
    try { localStorage.setItem('wd_theme', theme); } catch(e) {}
  }
  const btn = document.getElementById('themeToggleBtn');
  if (btn) {
    btn.setAttribute('aria-pressed', theme === 'dark' ? 'true' : 'false');
    btn.title = theme === 'dark' ? 'Mudar para tema claro' : 'Mudar para tema escuro';
  }
}

function toggleTheme() {
  const current = document.documentElement.getAttribute('data-theme') || 'dark';
  const next = current === 'dark' ? 'light' : 'dark';
  setTheme(next, true);
  if (typeof showToast === 'function') {
    showToast(next === 'dark' ? 'Tema escuro ativado' : 'Tema claro ativado');
  }
}

if (typeof document !== 'undefined') {
  initTheme();
}

document.addEventListener('DOMContentLoaded', () => {
  initTheme();
  pollGlobalStatus();
  setInterval(pollGlobalStatus, 3000);
});
"""

# Helper to generate HTML with common header & navbar
def generate_html_page(title, active_tab, body_content):
    tabs = [
        ("wifi", "/wifi", "fa-wifi", "WiFi"),
        ("gps", "/gps", "fa-location-dot", "GPS"),
        ("battery", "/battery", "fa-battery-three-quarters", "Bateria"),
        ("control", "/control", "fa-gamepad", "Comandos"),
        ("config", "/config", "fa-gear", "Configurações"),
        ("sd", "/sd", "fa-folder", "Cartão SD")
    ]
    nav_links = ""
    for tid, url, icon, label in tabs:
        act = "active" if active_tab == tid else ""
        nav_links += f'<a href="{url}" class="nav-item {act}"><i class="fa-solid {icon}"></i> {label}</a>\n'

    return f"""<!DOCTYPE html>
<html lang="pt">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>{title} - WindDragons Rover</title>
  <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.1/css/all.min.css">
  <link rel="stylesheet" href="/style.css?v={ROVER_VER_RAW}">
  <script>
    (function(){{
      var t = localStorage.getItem('wd_theme') || 'dark';
      document.documentElement.setAttribute('data-theme', t);
    }})();
  </script>
  <script src="/app.js?v={ROVER_VER_RAW}"></script>
</head>
<body>
  <header class="navbar">
    <a href="/" class="brand">
      <img src="/assets/logo_black_800.png" alt="WindDragons Logo" class="brand-logo logo-light" style="height:36px;width:auto;max-width:40px;object-fit:contain;display:none;">
      <img src="/assets/logo_white_800.png" alt="WindDragons Logo" class="brand-logo logo-dark" style="height:36px;width:auto;max-width:40px;object-fit:contain;display:inline-block;">
      <span>WindDragons</span> <span id="navRoverId">Rover</span>
    </a>
    <nav class="nav-links">
      {nav_links}
    </nav>
    <div class="nav-actions">
      <a href="/config" id="navVersionBadge" class="badge" style="background:rgba(6,182,212,0.12);border:1px solid rgba(6,182,212,0.3);color:var(--primary);text-decoration:none;font-size:0.75rem;display:inline-flex;align-items:center;gap:6px;" title="Ver detalhes de firmware nas Configurações">
        <i class="fa-solid fa-code-branch"></i> <span id="navLafvinVer">Lafvin: {ROVER_VER_STR}</span> &bull; <span id="navC6Ver">C6: ...</span>
      </a>
      <span id="navWifiBadge" class="badge badge-sta">
        <i class="fa-solid fa-wifi"></i> A carregar...
      </span>
      <button type="button" class="theme-toggle" id="themeToggleBtn" onclick="toggleTheme()" title="Alternar tema claro/escuro" aria-label="Alternar tema claro/escuro">
        <i class="fa-solid fa-sun icon-sun"></i>
        <i class="fa-solid fa-moon icon-moon"></i>
      </button>
    </div>
  </header>

  <main class="container">
    {body_content}
  </main>

  <footer style="text-align:center;color:var(--muted);font-size:0.75rem;margin-top:24px;display:flex;justify-content:center;align-items:center;gap:12px;flex-wrap:wrap;padding:0 16px;">
    <span>WindDragons Autonomous Surface Rover / Buoy &copy; 2026</span>
    <span>&bull;</span>
    <span>Master Lafvin: <b style="color:var(--green);" id="footerLafvinVer">{ROVER_VER_STR}</b></span>
    <span>&bull;</span>
    <span>Coprocessador C6: <b style="color:var(--yellow);" id="footerC6Ver">--</b></span>
    <span>&bull;</span>
    <span>Pacote Bundle: <b style="color:var(--primary);" id="footerBundleVer">{ROVER_VER_STR}</b></span>
  </footer>
</body>
</html>
"""

def generate_base_html_page(title, active_tab, body_content, extra_head=""):
    tabs = [
        ("mission", "/mission", "fa-flag-checkered", "Missão"),
        ("portal", "/portal", "fa-cloud", "Portal Cloud"),
        ("config", "/config", "fa-gear", "Configuração"),
        ("wifi", "/wifi", "fa-wifi", "WiFi Base"),
        ("sd", "/sd", "fa-folder", "Cartão SD")
    ]
    nav_links = ""
    for tid, url, icon, label in tabs:
        act = "active" if active_tab == tid else ""
        nav_links += f'<a href="{url}" class="nav-item {act}"><i class="fa-solid {icon}"></i> {label}</a>\n'

    return f"""<!DOCTYPE html>
<html lang="pt">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no, viewport-fit=cover">
  <title>{title} - WindDragons Base Station</title>
  <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.1/css/all.min.css">
  <link rel="stylesheet" href="/style.css?v={BASE_VER_RAW}">
  {extra_head}
  <script>
    (function(){{
      var t = localStorage.getItem('wd_theme') || 'dark';
      document.documentElement.setAttribute('data-theme', t);
    }})();
  </script>
  <script src="/app.js?v={BASE_VER_RAW}"></script>
</head>
<body>
  <header class="navbar">
    <a href="/" class="brand">
      <img src="/assets/logo_black_800.png" alt="WindDragons Logo" class="brand-logo logo-light" style="height:32px;width:auto;max-width:36px;object-fit:contain;display:none;">
      <img src="/assets/logo_white_800.png" alt="WindDragons Logo" class="brand-logo logo-dark" style="height:32px;width:auto;max-width:36px;object-fit:contain;display:inline-block;">
      <span>WindDragons</span> <span class="brand-sub">Base Station</span>
    </a>
    <nav class="nav-links">
      {nav_links}
    </nav>
    <div class="nav-actions">
      <a href="/config" id="navVersionBadge" class="badge badge-hide-mobile" style="background:rgba(6,182,212,0.12);border:1px solid rgba(6,182,212,0.3);color:var(--primary);text-decoration:none;font-size:0.75rem;display:inline-flex;align-items:center;gap:6px;" title="Ver versões das placas e atualização OTA na página de Configuração">
        <i class="fa-solid fa-code-branch"></i> <span id="navLafvinVer">Lafvin: {BASE_VER_STR}</span> &bull; <span id="navC6Ver">C6: ...</span>
      </a>
      <span id="navOpStateBadge" class="badge" style="background:#64748b;color:#fff;font-weight:700;">
        <i class="fa-solid fa-flag"></i> <span id="navOpStateText">STORAGE</span>
      </span>
      <span id="navStationBadge" class="badge badge-hide-mobile" style="background:rgba(2,132,199,0.2);color:#38bdf8;border:1px solid rgba(56,189,248,0.3);font-family:monospace;">
        <i class="fa-solid fa-fingerprint"></i> <span id="navStationId">ID Base</span>
      </span>
      <span id="navWifiBadge" class="badge badge-sta">
        <i class="fa-solid fa-wifi"></i> A carregar...
      </span>
      <button type="button" class="theme-toggle" id="themeToggleBtn" onclick="toggleTheme()" title="Alternar tema claro/escuro" aria-label="Alternar tema claro/escuro">
        <i class="fa-solid fa-sun icon-sun"></i>
        <i class="fa-solid fa-moon icon-moon"></i>
      </button>
    </div>
  </header>

  <main class="container mission-container">
    {body_content}
  </main>

  <footer style="text-align:center;color:var(--muted);font-size:0.75rem;margin-top:24px;display:flex;justify-content:center;align-items:center;gap:12px;flex-wrap:wrap;padding:0 16px;">
    <span>WindDragons Telemetry Base Station &copy; 2026</span>
    <span>&bull;</span>
    <span>Master Lafvin: <b style="color:var(--green);" id="footerLafvinVer">{BASE_VER_STR}</b></span>
    <span>&bull;</span>
    <span>Coprocessador C6: <b style="color:var(--yellow);" id="footerC6Ver">--</b></span>
    <span>&bull;</span>
    <span>Pacote Bundle: <b style="color:var(--primary);" id="footerBundleVer">{BASE_VER_STR}</b></span>
  </footer>
</body>
</html>
"""


# ----------------------------------------------------------------------
# 3. PAGES
# ----------------------------------------------------------------------

# GPS Page (index.html & gps.html)
GPS_CONTENT = """
<style>
.rate-btn { flex: 1; min-width: 60px; padding: 10px 6px; border-radius: 8px; border: 1px solid var(--card-border); background: rgba(15,23,42,0.6); color: var(--muted); cursor: pointer; font-weight: 600; transition: all 0.2s ease; display: flex; flex-direction: column; align-items: center; gap: 4px; }
.rate-btn.active { background: rgba(6,182,212,0.15); border-color: var(--primary); color: var(--text); box-shadow: 0 0 12px rgba(6,182,212,0.25); }
.rate-btn:hover:not(.active) { border-color: var(--muted); color: var(--text); }
.rate-btn .sub { font-size: 0.72rem; font-weight: normal; color: var(--muted); }
.rate-btn.active .sub { color: var(--primary); }
</style>

<div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;background:rgba(15,23,42,0.65);padding:10px 14px;border-radius:10px;border:1px solid var(--card-border);margin-bottom:16px;font-size:0.83rem;">
  <div style="display:flex;align-items:center;gap:8px;">
    <i class="fa-solid fa-microchip" style="color:var(--primary);"></i>
    <span style="color:var(--muted);">Master Lafvin:</span>
    <strong style="color:var(--green);" id="mainLafvinVer">v2.1.0</strong>
  </div>
  <div style="display:flex;align-items:center;gap:8px;">
    <i class="fa-solid fa-satellite-dish" style="color:var(--yellow);"></i>
    <span style="color:var(--muted);">Coprocessador C6:</span>
    <strong style="color:var(--yellow);" id="mainC6Ver">A detetar...</strong>
  </div>
  <div style="display:flex;align-items:center;gap:8px;">
    <i class="fa-solid fa-box-archive" style="color:var(--primary);"></i>
    <span style="color:var(--muted);">Pacote OTA:</span>
    <strong style="color:var(--primary);" id="mainBundleVer">v2.1.0</strong>
  </div>
  <div>
    <a href="/config" class="badge" style="background:rgba(6,182,212,0.15);color:var(--primary);border:1px solid rgba(6,182,212,0.3);text-decoration:none;font-size:0.75rem;padding:4px 10px;">
      <i class="fa-solid fa-cloud-arrow-up"></i> Atualizar Firmware
    </a>
  </div>
</div>

<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-location-dot"></i> Posicionamento e Navegação Quectel LC29H</span>
  </div>

  <div class="grid-4">
    <div class="stat-box">
      <div class="stat-label">Estado Satélites</div>
      <div class="stat-value" id="gpsFix" style="color:var(--red);">A ler...</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Velocidade</div>
      <div class="stat-value" id="gpsSpeed" style="color:var(--primary);">0.0 kn</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Rumo Proa</div>
      <div class="stat-value" id="gpsHeading">0°</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Modo Motor</div>
      <div class="stat-value" id="motorMode" style="color:var(--yellow);">idle</div>
    </div>
  </div>

  <div class="grid-2" style="margin-top:16px;">
    <div class="stat-box">
      <div class="stat-label">Latitude (WGS84)</div>
      <div class="stat-value" id="gpsLat" style="font-size:1.6rem;">0.000000</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Longitude (WGS84)</div>
      <div class="stat-value" id="gpsLng" style="font-size:1.6rem;">0.000000</div>
    </div>
  </div>

  <div style="margin-top:20px;" class="btn-group">
    <a id="osmLink" href="https://www.openstreetmap.org" target="_blank" class="btn btn-primary">
      <i class="fa-solid fa-map"></i> Ver no OpenStreetMap
    </a>
    <a id="gmapsLink" href="https://maps.google.com" target="_blank" class="btn btn-secondary">
      <i class="fa-solid fa-location-dot"></i> Google Maps
    </a>
  </div>

  <!-- Secção Ponto Home / Return to Launch (RTL) em RAM -->
  <div style="margin-top:18px;background:rgba(0,0,0,0.25);padding:14px;border-radius:10px;border:1px solid var(--card-border);">
    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;margin-bottom:10px;">
      <span style="font-weight:700;color:var(--text);font-size:0.95rem;">
        <i class="fa-solid fa-house" style="color:var(--primary);"></i> Ponto Home / Return to Launch (RTL)
      </span>
      <span id="homeBadge" class="badge" style="background:rgba(245,158,11,0.15);color:var(--yellow);border:1px solid var(--yellow);">
        HOME NÃO DEFINIDO
      </span>
    </div>
    <div class="grid-4" style="margin-bottom:12px;">
      <div class="stat-box">
        <div class="stat-label">Latitude Home</div>
        <div class="stat-value" id="homeLatVal" style="font-size:1.1rem;">--</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Longitude Home</div>
        <div class="stat-value" id="homeLngVal" style="font-size:1.1rem;">--</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Distância até Home</div>
        <div class="stat-value" id="homeDistVal" style="font-size:1.1rem;color:var(--primary);">--</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Rumo p/ Home</div>
        <div class="stat-value" id="homeCourseVal" style="font-size:1.1rem;">--</div>
      </div>
    </div>
    <div style="display:flex;gap:10px;flex-wrap:wrap;align-items:center;">
      <button type="button" class="btn btn-primary" onclick="setGpsHome()">
        <i class="fa-solid fa-location-dot"></i> Definir Posição Atual como Home (SET RTL)
      </button>
      <button type="button" class="btn btn-secondary" onclick="triggerGpsRtl()">
        <i class="fa-solid fa-house"></i> Ativar RTL (Regressar a Home)
      </button>
      <button type="button" class="btn btn-secondary" onclick="clearGpsHome()">
        <i class="fa-solid fa-trash-can"></i> Limpar Home
      </button>
      <span id="homeFeedback" style="font-size:0.82rem;color:var(--green);font-weight:600;"></span>
    </div>
    <div style="margin-top:10px;padding-top:10px;border-top:1px solid rgba(255,255,255,0.06);display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:8px;">
      <span style="font-size:0.82rem;color:var(--muted);"><i class="fa-solid fa-bullseye" style="color:var(--primary);"></i> <strong>Raio de Chegada RTL:</strong> <span id="rtlRadLbl" style="color:var(--green);font-weight:700;">1.0 m</span> (desacelera aos 3.5 m)</span>
      <div style="display:flex;gap:6px;flex-wrap:wrap;">
        <button type="button" class="btn btn-secondary" style="padding:4px 10px;font-size:0.78rem;" onclick="setRtlRadius(0.8)">0.8 m</button>
        <button type="button" class="btn btn-primary" style="padding:4px 10px;font-size:0.78rem;" onclick="setRtlRadius(1.0)">1.0 m (Rec.)</button>
        <button type="button" class="btn btn-secondary" style="padding:4px 10px;font-size:0.78rem;" onclick="setRtlRadius(1.5)">1.5 m</button>
        <button type="button" class="btn btn-secondary" style="padding:4px 10px;font-size:0.78rem;" onclick="setRtlRadius(2.5)">2.5 m</button>
      </div>
    </div>
  </div>

  <!-- MAPA TÁTICO GPS & SIMULADOR DE ROTA E MANOBRA RTL -->
  <link rel="stylesheet" href="/leaflet/leaflet.css" onerror="this.onerror=null;this.href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css';">
  <script src="/leaflet/leaflet.js" onerror="this.onerror=null;var s=document.createElement('script');s.src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js';document.head.appendChild(s);"></script>

  <div style="margin-top:18px;background:rgba(0,0,0,0.28);padding:16px;border-radius:12px;border:1px solid var(--card-border);">
    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;margin-bottom:12px;">
      <div>
        <div style="font-weight:700;color:var(--text);font-size:1.0rem;display:flex;align-items:center;gap:8px;">
          <i class="fa-solid fa-route" style="color:var(--primary);"></i> Mapa de Navegação &amp; Trajetória RTL (com Manobra de Viragem)
        </div>
        <div style="font-size:0.78rem;color:var(--muted);margin-top:2px;">
          Simula em tempo real a curva hidrodinâmica de inversão de marcha (leme proporcional <code>1.8x</code>) + reta de cruzeiro + desaceleração final até ao Home.
        </div>
      </div>
      <div style="display:flex;gap:6px;flex-wrap:wrap;align-items:center;">
        <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.78rem;" onclick="centerGpsMap()">
          <i class="fa-solid fa-compress"></i> Enquadrar Rover + Home
        </button>
        <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.78rem;" onclick="lockCurrentRtlRoute()">
          <i class="fa-solid fa-thumbtack"></i> Fixar Rota Atual
        </button>
        <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.78rem;" onclick="clearGpsTrail()">
          <i class="fa-solid fa-eraser"></i> Limpar Rasto
        </button>
      </div>
    </div>

    <!-- Telemetria da Manobra de Dar a Volta -->
    <div class="grid-4" style="margin-bottom:12px;">
      <div class="stat-box" style="padding:10px 12px;">
        <div class="stat-label">Manobra de Viragem</div>
        <div class="stat-value" id="manTurnDir" style="font-size:0.98rem;color:#f59e0b;">A aguardar Home...</div>
      </div>
      <div class="stat-box" style="padding:10px 12px;">
        <div class="stat-label">Leme &amp; Propulsão RTL</div>
        <div class="stat-value" id="manRudderThr" style="font-size:0.98rem;color:var(--primary);">Leme 0% &bull; Motor 0%</div>
      </div>
      <div class="stat-box" style="padding:10px 12px;">
        <div class="stat-label">Percurso Real c/ Curva</div>
        <div class="stat-value" id="manTotalDist" style="font-size:0.98rem;color:var(--green);">-- m</div>
      </div>
      <div class="stat-box" style="padding:10px 12px;">
        <div class="stat-label">Tempo Estimado (ETA)</div>
        <div class="stat-value" id="manEta" style="font-size:0.98rem;">-- s</div>
      </div>
    </div>

    <!-- Vista Dupla: Mapa Satélite/OSM (Esquerda) + Plotter Tático Métrico 2D da Manobra (Direita) -->
    <div class="grid-2" style="gap:14px;align-items:stretch;">
      <!-- Painel 1: Mapa Georreferenciado Leaflet (Satélite / OSM) -->
      <div style="display:flex;flex-direction:column;background:#091124;border:1px solid var(--card-border);border-radius:10px;overflow:hidden;">
        <div style="padding:8px 12px;background:rgba(15,23,42,0.85);border-bottom:1px solid var(--card-border);display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:6px;">
          <span style="font-size:0.8rem;font-weight:700;color:var(--text);"><i class="fa-solid fa-earth-europe" style="color:var(--primary);"></i> Mapa GPS / Satélite</span>
          <div style="display:flex;gap:4px;">
            <button type="button" id="btnLayerSat" class="btn btn-primary" style="padding:3px 8px;font-size:0.72rem;" onclick="setGpsMapLayer('sat')">Satélite</button>
            <button type="button" id="btnLayerOsm" class="btn btn-secondary" style="padding:3px 8px;font-size:0.72rem;" onclick="setGpsMapLayer('osm')">Mapa Rua</button>
            <button type="button" id="btnAutoFollow" class="btn btn-primary" style="padding:3px 8px;font-size:0.72rem;" onclick="toggleGpsAutoFollow()">Auto-Zoom: ON</button>
          </div>
        </div>
        <div id="roverGpsMap" style="width:100%;height:340px;background:#0a1628;position:relative;"></div>
      </div>

      <!-- Painel 2: Radar / Plotter Tático Métrico 2D (Alta Precisão para Curta Distância 1m..30m) -->
      <div style="display:flex;flex-direction:column;background:#091124;border:1px solid var(--card-border);border-radius:10px;overflow:hidden;">
        <div style="padding:8px 12px;background:rgba(15,23,42,0.85);border-bottom:1px solid var(--card-border);display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:6px;">
          <span style="font-size:0.8rem;font-weight:700;color:var(--text);"><i class="fa-solid fa-compass" style="color:#f59e0b;"></i> Plotter Tático da Manobra (Escala Métrica 1:1)</span>
          <div style="display:flex;align-items:center;gap:6px;">
            <span style="font-size:0.72rem;color:var(--muted);">Raio Curva Casco:</span>
            <select id="hullTurnRadSel" onchange="updateTurnRadiusSetting(this.value)" style="width:auto;margin:0;padding:2px 6px;font-size:0.72rem;background:#0f172a;border:1px solid var(--card-border);border-radius:6px;color:var(--text);">
              <option value="1.1">1.1 m (Ágil)</option>
              <option value="1.6" selected>1.6 m (Padrão)</option>
              <option value="2.3">2.3 m (Largo)</option>
            </select>
          </div>
        </div>
        <div style="position:relative;width:100%;height:340px;background:#071022;">
          <canvas id="tacticalManeuverCanvas" style="width:100%;height:100%;display:block;"></canvas>
        </div>
      </div>
    </div>

    <!-- Legenda Visual da Rota e Fases da Manobra -->
    <div style="margin-top:10px;display:flex;flex-wrap:wrap;gap:14px;align-items:center;justify-content:space-between;font-size:0.76rem;color:var(--muted);padding-top:8px;border-top:1px solid rgba(255,255,255,0.06);">
      <div style="display:flex;flex-wrap:wrap;gap:14px;align-items:center;">
        <span style="display:inline-flex;align-items:center;gap:6px;"><span style="width:16px;height:4px;background:#f59e0b;display:inline-block;border-radius:2px;"></span> <strong>1. Manobra de Dar a Volta</strong> (Curva de alinhamento)</span>
        <span style="display:inline-flex;align-items:center;gap:6px;"><span style="width:16px;height:4px;background:#ec4899;display:inline-block;border-radius:2px;"></span> <strong>2. Reta Cruzeiro RTL</strong> (Motor 50%)</span>
        <span style="display:inline-flex;align-items:center;gap:6px;"><span style="width:16px;height:4px;background:#10b981;display:inline-block;border-radius:2px;"></span> <strong>3. Aproximação Suave</strong> (&le; 3.5 m &bull; Motor 28%)</span>
        <span style="display:inline-flex;align-items:center;gap:6px;"><span style="width:16px;height:3px;border-top:2px dashed #a855f7;display:inline-block;"></span> <strong>Rota RTL Comandada</strong> (Fixada no início)</span>
        <span style="display:inline-flex;align-items:center;gap:6px;"><span style="width:16px;height:3px;background:#38bdf8;display:inline-block;border-radius:2px;"></span> <strong>Rasto Real na Água</strong></span>
      </div>
      <span id="manLockStatus" style="color:#a855f7;font-weight:600;"></span>
    </div>
  </div>
</div>

<!-- Painel de Configuração Quectel LC29H -->
<div class="card" style="margin-top:20px;">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
    <span><i class="fa-solid fa-satellite-dish"></i> Configuração Quectel LC29H (Dual-Band L1/L5)</span>
    <span id="gpsSaveBadge" class="badge" style="display:none;background:rgba(16,185,129,0.2);color:var(--green);border:1px solid var(--green);">
      <i class="fa-solid fa-check"></i> Aplicado
    </span>
  </div>

  <div style="margin:12px 0;background:rgba(0,0,0,0.25);padding:14px;border-radius:10px;border:1px solid var(--card-border);">
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;flex-wrap:wrap;gap:6px;">
      <span class="stat-label" style="font-weight:600;color:var(--text);font-size:0.9rem;">
        <i class="fa-solid fa-gauge-high"></i> Taxa de Atualização de Navegação:
      </span>
      <span id="rateLabel" style="font-size:0.8rem;color:var(--primary);font-weight:600;">1 Hz &bull; 1000 ms</span>
    </div>
    <div style="display:grid;grid-template-columns:repeat(4,1fr);gap:8px;margin-bottom:12px;">
      <button type="button" class="rate-btn active" id="btnRate1" onclick="selectRate(1)"><span style="font-size:1.1rem;font-weight:bold;">1 Hz</span><span class="sub">1000 ms</span></button>
      <button type="button" class="rate-btn" id="btnRate2" onclick="selectRate(2)"><span style="font-size:1.1rem;font-weight:bold;">2 Hz</span><span class="sub">500 ms</span></button>
      <button type="button" class="rate-btn" id="btnRate5" onclick="selectRate(5)"><span style="font-size:1.1rem;font-weight:bold;">5 Hz</span><span class="sub">200 ms &bull; Rec.</span></button>
      <button type="button" class="rate-btn" id="btnRate10" onclick="selectRate(10)"><span style="font-size:1.1rem;font-weight:bold;">10 Hz</span><span class="sub">100 ms &bull; Max</span></button>
    </div>
    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;padding-top:10px;border-top:1px solid rgba(255,255,255,0.06);">
      <label style="display:flex;align-items:center;gap:8px;font-size:0.85rem;color:var(--text);cursor:pointer;">
        <input type="checkbox" id="chkSaveFlash" checked style="accent-color:var(--primary);width:16px;height:16px;">
        <span>Gravar na Flash NVRAM ($PAIR513)</span>
      </label>
      <button type="button" class="btn btn-primary" onclick="applyGpsRate()"><i class="fa-solid fa-bolt"></i> Aplicar ao GPS</button>
    </div>
  </div>

  <div style="margin-top:12px;background:rgba(0,0,0,0.2);padding:12px;border-radius:8px;border:1px solid var(--card-border);">
    <div style="font-size:0.85rem;color:var(--muted);margin-bottom:8px;font-weight:600;"><i class="fa-solid fa-terminal"></i> Envio Direto de Comandos ($PAIR / NMEA):</div>
    <div style="display:flex;gap:8px;flex-wrap:wrap;">
      <input type="text" id="gpsCustomCmd" placeholder="Ex: PAIR004 ou PAIR067 ou PAIR051" style="flex:1;min-width:180px;background:rgba(15,23,42,0.8);border:1px solid var(--card-border);border-radius:6px;padding:8px 12px;color:var(--text);font-family:monospace;font-size:0.85rem;">
      <button type="button" class="btn btn-secondary" onclick="sendCustomGpsCmd()"><i class="fa-solid fa-paper-plane"></i> Enviar</button>
    </div>
    <div id="cmdFeedback" style="font-size:0.78rem;color:var(--muted);margin-top:6px;font-family:monospace;"></div>
  </div>
</div>

<!-- Painel Bússola 9-DOF GY-BNO055 -->
<div class="card" style="margin-top:20px;">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
    <span><i class="fa-solid fa-compass"></i> Telemetria IMU 9-DOF GY-BNO055 (J_EXP: IO1/IO11)</span>
    <span id="cmpBadge" class="badge" style="background:rgba(245,158,11,0.15);color:var(--yellow);border:1px solid var(--yellow);">
      AGUARDAR SENSOR (GPS COG)
    </span>
  </div>
  <div class="grid-4" style="margin-top:10px;">
    <div class="stat-box">
      <div class="stat-label">Fonte de Rumo</div>
      <div class="stat-value" id="cmpSrc" style="font-size:1.1rem;color:var(--primary);">GPS COG</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Inclinação (Roll / Pitch)</div>
      <div class="stat-value" id="cmpTilt" style="font-size:1.1rem;">0.0° / 0.0°</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Calibração (Sys / Mag)</div>
      <div class="stat-value" id="cmpCal" style="font-size:1.1rem;color:var(--green);">0/3 &bull; 0/3</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Offset Proa</div>
      <div class="stat-value" id="cmpOff" style="font-size:1.1rem;">0.0°</div>
    </div>
  </div>
  <div style="margin-top:12px;display:flex;gap:10px;flex-wrap:wrap;align-items:center;">
    <button type="button" class="btn btn-primary" onclick="zeroCompass()"><i class="fa-solid fa-compass-drafting"></i> Alinhar Proa Atual = 0° (Norte)</button>
    <button type="button" class="btn btn-secondary" onclick="resetCompassOffset()"><i class="fa-solid fa-rotate-left"></i> Repor Offset (0.0°)</button>
    <a href="/config#compassCard" class="btn btn-secondary"><i class="fa-solid fa-Sliders"></i> Depurar / Calibrar BNO055</a>
    <span id="cmpFeedback" style="font-size:0.8rem;color:var(--green);"></span>
  </div>
</div>

<script>
function setGpsHome() {
  fetch('/api/gps/home', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({use_current: true})
  }).then(r => r.json()).then(res => {
    const el = document.getElementById('homeFeedback');
    if (el) {
      el.style.color = res.success ? 'var(--green)' : 'var(--red)';
      el.innerText = res.msg || 'OK';
      setTimeout(() => el.innerText = '', 4000);
    }
    if (typeof showToast === 'function' && res.msg) showToast(res.msg, !res.success);
  });
}
function clearGpsHome() {
  fetch('/api/gps/home', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({clear: true})
  }).then(r => r.json()).then(res => {
    const el = document.getElementById('homeFeedback');
    if (el) {
      el.style.color = 'var(--yellow)';
      el.innerText = res.msg || 'Home limpo';
      setTimeout(() => el.innerText = '', 4000);
    }
    if (typeof showToast === 'function' && res.msg) showToast(res.msg, false);
  });
}
function triggerGpsRtl() {
  lockCurrentRtlRoute(true);
  fetch('/api/control/action', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({action: 7})
  }).then(r => r.json()).then(res => {
    const el = document.getElementById('homeFeedback');
    if (el) {
      el.style.color = res.success ? 'var(--green)' : 'var(--red)';
      el.innerText = res.msg || 'OK';
      setTimeout(() => el.innerText = '', 4000);
    }
    if (typeof showToast === 'function' && res.msg) showToast(res.msg, !res.success);
  });
}
function setRtlRadius(m) {
  currentRtlRadiusM = Number(m) || 1.0;
  fetch('/api/gps/home', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({rtl_radius_m: m})
  }).then(r => r.json()).then(res => {
    const lbl = document.getElementById('rtlRadLbl');
    if (lbl) lbl.innerText = Number(m).toFixed(1) + ' m';
    const el = document.getElementById('homeFeedback');
    if (el) {
      el.style.color = 'var(--green)';
      el.innerText = res.msg || ('Raio RTL: ' + m + ' m');
      setTimeout(() => el.innerText = '', 4000);
    }
    if (typeof showToast === 'function' && res.msg) showToast(res.msg, false);
    if (lastGpsState) updateGpsMapAndPlotter(lastGpsState, lastActState);
  });
}
function zeroCompass() {
  fetch('/api/compass/calibrate', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({zero: true})
  }).then(r => r.json()).then(res => {
    const el = document.getElementById('cmpFeedback');
    if (el) { el.innerText = res.msg || 'OK'; setTimeout(() => el.innerText = '', 4000); }
  });
}
function resetCompassOffset() {
  fetch('/api/compass/calibrate', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({offset: 0})
  }).then(r => r.json()).then(res => {
    const el = document.getElementById('cmpFeedback');
    if (el) { el.innerText = res.msg || 'OK'; setTimeout(() => el.innerText = '', 4000); }
  });
}
let selectedRate = 1, rateInitialized = false;
function selectRate(hz) {
  selectedRate = hz;
  [1, 2, 5, 10].forEach(h => {
    const el = document.getElementById('btnRate' + h);
    if (el) el.classList.toggle('active', h === hz);
  });
  const lbl = document.getElementById('rateLabel');
  if (lbl) {
    const desc = hz === 1 ? '1000 ms • Económico' : (hz === 2 ? '500 ms • Moderado' : (hz === 5 ? '200 ms • Recomendado' : '100 ms • Alta Taxa'));
    lbl.innerText = hz + ' Hz • ' + desc;
  }
}
function applyGpsRate() {
  const saveFlash = document.getElementById('chkSaveFlash').checked;
  const badge = document.getElementById('gpsSaveBadge');
  fetch('/api/gps/rate', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({rate_hz: selectedRate, save_flash: saveFlash})
  }).then(r => r.json()).then(res => {
    if (badge) {
      badge.style.display = 'inline-flex';
      badge.innerHTML = '<i class="fa-solid fa-check"></i> ' + (res.msg || (selectedRate + ' Hz Ativo'));
      setTimeout(() => { badge.style.display = 'none'; }, 4000);
    }
  }).catch(e => { alert('Erro ao comunicar com o Rover: ' + e); });
}
function sendCustomGpsCmd() {
  const input = document.getElementById('gpsCustomCmd');
  const fb = document.getElementById('cmdFeedback');
  const val = input.value.trim();
  if (!val) return;
  fetch('/api/gps/command', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({cmd: val})
  }).then(r => r.json()).then(res => {
    if (fb) fb.innerText = res.msg || 'Instrução enviada!';
    input.value = '';
    setTimeout(() => { if (fb) fb.innerText = ''; }, 5000);
  }).catch(e => { if (fb) fb.innerText = 'Falha: ' + e; });
}
setInterval(() => {
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      const g = data.gps;
      if (!g) return;
      document.getElementById('gpsFix').innerText = g.fix ? ('FIX (' + g.satellites + ' sats)') : 'SEM FIX';
      document.getElementById('gpsFix').style.color = g.fix ? 'var(--green)' : 'var(--red)';
      document.getElementById('gpsSpeed').innerText = (g.speed_kn || 0).toFixed(1) + ' kn';
      document.getElementById('gpsHeading').innerText = (g.heading || 0).toFixed(0) + '°';
      document.getElementById('motorMode').innerText = (data.actuators && data.actuators.motor_status_str) ? data.actuators.motor_status_str : 'idle';
      document.getElementById('gpsLat').innerText = (g.lat || 0).toFixed(6);
      document.getElementById('gpsLng').innerText = (g.lng || 0).toFixed(6);
      document.getElementById('osmLink').href = 'https://www.openstreetmap.org/?mlat=' + g.lat + '&mlon=' + g.lng + '#map=18/' + g.lat + '/' + g.lng;
      document.getElementById('gmapsLink').href = 'https://maps.google.com/?q=' + g.lat + ',' + g.lng;
      if (g.rate_hz && !rateInitialized) {
        selectRate(g.rate_hz);
        rateInitialized = true;
      }
      const cb = document.getElementById('cmpBadge');
      if (cb) {
        cb.innerText = g.compass_active ? 'BNO055 ONLINE (NDOF)' : 'AGUARDAR SENSOR (GPS COG)';
        cb.style.color = g.compass_active ? 'var(--green)' : 'var(--yellow)';
        cb.style.borderColor = g.compass_active ? 'var(--green)' : 'var(--yellow)';
        cb.style.background = g.compass_active ? 'rgba(16,185,129,0.2)' : 'rgba(245,158,11,0.15)';
      }
      const cs = document.getElementById('cmpSrc');
      if (cs) cs.innerText = g.compass_active ? 'GY-BNO055' : 'GPS COG';
      const ct = document.getElementById('cmpTilt');
      if (ct && g.roll !== undefined) ct.innerText = (g.roll || 0).toFixed(1) + '° / ' + (g.pitch || 0).toFixed(1) + '°';
      const cc = document.getElementById('cmpCal');
      if (cc && g.compass_cal_sys !== undefined) cc.innerText = (g.compass_cal_sys || 0) + '/3 • ' + (g.compass_cal_mag || 0) + '/3';
      const co = document.getElementById('cmpOff');
      if (co && g.compass_offset !== undefined) co.innerText = (g.compass_offset || 0).toFixed(1) + '°';
      const hb = document.getElementById('homeBadge');
      if (hb) {
        hb.innerText = g.home_set ? 'HOME DEFINIDO (RAM)' : 'HOME NÃO DEFINIDO';
        hb.style.color = g.home_set ? 'var(--green)' : 'var(--yellow)';
        hb.style.borderColor = g.home_set ? 'var(--green)' : 'var(--yellow)';
        hb.style.background = g.home_set ? 'rgba(16,185,129,0.2)' : 'rgba(245,158,11,0.15)';
      }
      const hLat = document.getElementById('homeLatVal');
      if (hLat) hLat.innerText = g.home_set ? (g.home_lat || 0).toFixed(6) : '--';
      const hLng = document.getElementById('homeLngVal');
      if (hLng) hLng.innerText = g.home_set ? (g.home_lng || 0).toFixed(6) : '--';
      const hDist = document.getElementById('homeDistVal');
      if (hDist) hDist.innerText = g.home_set ? ((g.home_dist_m || 0).toFixed(1) + ' m') : '--';
      const hCrs = document.getElementById('homeCourseVal');
      if (hCrs) hCrs.innerText = g.home_set ? ((g.home_course_deg || 0).toFixed(0) + '°') : '--';
      updateGpsMapAndPlotter(g, data.actuators || {});
    }).catch(() => {});
}, 1000);

// =========================================================================
// MOTOR DE SIMULAÇÃO CINEMÁTICA RTL (MANOBRA DE DAR A VOLTA + ROTA) & MAPA
// =========================================================================
let currentRtlRadiusM = 1.0;
let hullMinTurnRadiusM = 1.6;
let gpsMap = null;
let gpsLayerSat = null;
let gpsLayerOsm = null;
let gpsAutoFollow = true;
let lastAutoFitMs = 0;
let lastGpsState = null;
let lastActState = {};
let lastMotorModeStr = 'idle';

// Camadas Leaflet
let markerRover = null;
let markerHome = null;
let markerTurnEnd = null;
let circleHomeArrival = null;
let circleHomeSlowdown = null;
let polyTurnManeuver = null;
let polyCruiseLine = null;
let polyFinalApproach = null;
let polyDirectSight = null;
let polyLockedRtl = null;
let polyGpsTrail = null;
let arrowMarkers = [];

// Histórico de Rasto Real e Rota RTL Comandada (Fixada)
let gpsTrailLatLngs = [];
let lockedRtlSim = null;
let lockedRtlTimeStr = '';

function wrapAngle180(deg) {
  let a = (deg + 180) % 360;
  if (a < 0) a += 360;
  return a - 180;
}

function wrapAngle360(deg) {
  let a = deg % 360;
  if (a < 0) a += 360;
  return a;
}

function latLngToMetersFromHome(lat, lng, homeLat, homeLng) {
  const rad = Math.PI / 180;
  const dLat = (lat - homeLat) * 111320.0;
  const dLng = (lng - homeLng) * 111320.0 * Math.cos(homeLat * rad);
  return { x: dLng, y: dLat }; // +x = Este, +y = Norte
}

function metersFromHomeToLatLng(x, y, homeLat, homeLng) {
  const rad = Math.PI / 180;
  const cosLat = Math.max(0.0001, Math.cos(homeLat * rad));
  const lat = homeLat + (y / 111320.0);
  const lng = homeLng + (x / (111320.0 * cosLat));
  return [lat, lng];
}

/**
 * Simula passo a passo (dt=0.12s) a trajetória física que o Rover vai executar
 * sob a lei de controlo do Coprocessador C6:
 *   rudder = constrain(headingError * 1.8, -100, 100)
 *   throttle = abs(headingError) > 60° ? 25% : (dist <= 3.5m ? 28% : 50%)
 */
function simulateRtlTrajectory(roverLat, roverLng, roverHeadingDeg, homeLat, homeLng, arrivalRadM, minTurnRadM) {
  const p0 = latLngToMetersFromHome(roverLat, roverLng, homeLat, homeLng);
  let x = p0.x;
  let y = p0.y;
  let hdg = wrapAngle360(roverHeadingDeg || 0);
  const dist0 = Math.hypot(x, y);

  // Curso inicial direto para o Home (0,0)
  const initCourseToHome = wrapAngle360(Math.atan2(-x, -y) * 180 / Math.PI);
  const initHeadingErr = wrapAngle180(initCourseToHome - hdg);
  const initRudder = Math.max(-100, Math.min(100, Math.round(initHeadingErr * 1.8)));
  const initThrottle = (dist0 <= arrivalRadM) ? 0 : (Math.abs(initHeadingErr) > 60 ? 25 : (dist0 <= 3.5 ? 28 : 50));

  const allPts = [{ x, y, hdg, phase: 'turn', dist: dist0, rud: initRudder, thr: initThrottle }];
  const turnPts = [];
  const cruisePts = [];
  const approachPts = [];
  let turnAlignedPt = null;
  let turnPhaseActive = Math.abs(initHeadingErr) > 14;
  let turnArcDistM = 0;
  let totalDistM = 0;
  let totalTimeS = 0;

  if (dist0 <= arrivalRadM) {
    return {
      alreadyAtHome: true,
      initDistM: dist0,
      initCourseToHome,
      initHeadingErr,
      initRudder: 0,
      initThrottle: 0,
      turnArcDistM: 0,
      totalDistM: 0,
      totalTimeS: 0,
      allPts,
      turnPts: [[roverLat, roverLng]],
      cruisePts: [],
      approachPts: [],
      allLatLngs: [[roverLat, roverLng]],
      turnAlignedPt: null
    };
  }

  if (turnPhaseActive) {
    turnPts.push(metersFromHomeToLatLng(x, y, homeLat, homeLng));
  } else if (dist0 > 3.5) {
    cruisePts.push(metersFromHomeToLatLng(x, y, homeLat, homeLng));
  } else {
    approachPts.push(metersFromHomeToLatLng(x, y, homeLat, homeLng));
  }

  const dt = 0.12;
  const maxSteps = 900; // até 108s
  for (let step = 0; step < maxSteps; step++) {
    const dist = Math.hypot(x, y);
    if (dist <= arrivalRadM) break;

    const targetCourse = wrapAngle360(Math.atan2(-x, -y) * 180 / Math.PI);
    const err = wrapAngle180(targetCourse - hdg);
    const rud = Math.max(-100, Math.min(100, Math.round(err * 1.8)));
    const thr = Math.abs(err) > 60 ? 25 : (dist <= 3.5 ? 28 : 50);

    // Velocidade hidrodinâmica na água (m/s) conforme potência do motor
    const speedMs = (thr <= 25) ? 0.52 : ((thr <= 30) ? 0.58 : 0.92);
    // Curvatura geométrica (1/m): a 100% de leme descreve arco de raio minTurnRadM
    const curvature = (rud / 100.0) / Math.max(0.6, minTurnRadM);
    const ds = Math.min(speedMs * dt, Math.max(0.05, dist - arrivalRadM));
    const dHdgDeg = (curvature * ds) * (180 / Math.PI);

    const midHdgRad = wrapAngle360(hdg + dHdgDeg * 0.5) * Math.PI / 180;
    x += ds * Math.sin(midHdgRad);
    y += ds * Math.cos(midHdgRad);
    hdg = wrapAngle360(hdg + dHdgDeg);

    totalDistM += ds;
    totalTimeS += dt;
    const newDist = Math.hypot(x, y);
    const newCourse = wrapAngle360(Math.atan2(-x, -y) * 180 / Math.PI);
    const newErr = wrapAngle180(newCourse - hdg);

    let phase = 'cruise';
    if (turnPhaseActive) {
      turnArcDistM += ds;
      phase = 'turn';
      const ll = metersFromHomeToLatLng(x, y, homeLat, homeLng);
      turnPts.push(ll);
      if (Math.abs(newErr) <= 12 || newDist <= arrivalRadM) {
        turnPhaseActive = false;
        turnAlignedPt = { x, y, latLng: ll, hdg, distFromHome: newDist, arcM: turnArcDistM };
        if (newDist > 3.5) {
          cruisePts.push(ll);
        } else {
          approachPts.push(ll);
        }
      }
    } else if (newDist > 3.5) {
      phase = 'cruise';
      const ll = metersFromHomeToLatLng(x, y, homeLat, homeLng);
      cruisePts.push(ll);
      if (newDist - ds <= 3.5) {
        approachPts.push(ll);
      }
    } else {
      phase = 'approach';
      const ll = metersFromHomeToLatLng(x, y, homeLat, homeLng);
      if (approachPts.length === 0 && cruisePts.length > 0) {
        approachPts.push(cruisePts[cruisePts.length - 1]);
      }
      approachPts.push(ll);
    }

    allPts.push({ x, y, hdg, phase, dist: newDist, rud, thr });
    if (newDist <= arrivalRadM + 0.02) break;
  }

  const allLatLngs = allPts.map(p => metersFromHomeToLatLng(p.x, p.y, homeLat, homeLng));
  return {
    alreadyAtHome: false,
    initDistM: dist0,
    initCourseToHome,
    initHeadingErr,
    initRudder,
    initThrottle,
    turnArcDistM,
    totalDistM,
    totalTimeS,
    allPts,
    turnPts,
    cruisePts,
    approachPts,
    allLatLngs,
    turnAlignedPt
  };
}

function updateTurnRadiusSetting(val) {
  hullMinTurnRadiusM = parseFloat(val) || 1.6;
  if (lastGpsState) updateGpsMapAndPlotter(lastGpsState, lastActState);
}

function createRoverBoatIcon(headingDeg, isRtl) {
  const h = Number(headingDeg) || 0;
  const hullColor = isRtl ? '#ec4899' : '#06b6d4';
  const html = `
    <div style="width:38px;height:38px;display:flex;align-items:center;justify-content:center;transform:rotate(${h}deg);filter:drop-shadow(0 2px 6px rgba(0,0,0,0.75));">
      <svg width="34" height="34" viewBox="0 0 36 36">
        <line x1="18" y1="0" x2="18" y2="8" stroke="#fbbf24" stroke-width="2.2" stroke-dasharray="2,2"/>
        <path d="M18 4 L27 27 L18 23 L9 27 Z" fill="${hullColor}" stroke="#ffffff" stroke-width="2" stroke-linejoin="round"/>
        <circle cx="18" cy="17" r="2.6" fill="#ffffff"/>
      </svg>
    </div>`;
  return L.divIcon({
    html: html,
    className: 'rover-boat-marker',
    iconSize: [38, 38],
    iconAnchor: [19, 19]
  });
}

function createHomePinIcon() {
  const html = `
    <div style="width:32px;height:32px;border-radius:50%;background:rgba(16,185,129,0.92);border:2px solid #ffffff;display:flex;align-items:center;justify-content:center;color:#052e16;font-weight:900;font-size:15px;box-shadow:0 0 12px rgba(16,185,129,0.7);">
      <i class="fa-solid fa-house"></i>
    </div>`;
  return L.divIcon({
    html: html,
    className: 'home-pin-marker',
    iconSize: [32, 32],
    iconAnchor: [16, 16]
  });
}

function createTurnEndIcon() {
  const html = `
    <div title="Fim da Curva: Proa alinhada com o Home" style="padding:2px 6px;border-radius:999px;background:#f59e0b;color:#0f172a;border:1.5px solid #fff;font-size:10px;font-weight:800;white-space:nowrap;box-shadow:0 2px 6px rgba(0,0,0,0.6);">
      ↺ Alinhado
    </div>`;
  return L.divIcon({
    html: html,
    className: 'turn-end-marker',
    iconSize: [64, 18],
    iconAnchor: [32, 9]
  });
}

function initGpsMapIfNeeded(lat, lng) {
  if (gpsMap || typeof L === 'undefined') return;
  const mapEl = document.getElementById('roverGpsMap');
  if (!mapEl) return;

  const startLat = (lat && Math.abs(lat) > 0.001) ? lat : 38.710201;
  const startLng = (lng && Math.abs(lng) > 0.001) ? lng : -8.982257;

  gpsMap = L.map('roverGpsMap', {
    center: [startLat, startLng],
    zoom: 20,
    maxZoom: 22,
    zoomControl: true
  });

  gpsLayerSat = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}', {
    maxZoom: 22,
    maxNativeZoom: 19,
    attribution: 'Esri Satellite'
  });

  gpsLayerOsm = L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 22,
    maxNativeZoom: 19,
    attribution: '&copy; OpenStreetMap'
  });

  gpsLayerSat.addTo(gpsMap);

  polyDirectSight = L.polyline([], { color: '#64748b', weight: 1.5, dashArray: '4,6', opacity: 0.7 }).addTo(gpsMap);
  polyLockedRtl = L.polyline([], { color: '#a855f7', weight: 3, dashArray: '6,6', opacity: 0.85 }).addTo(gpsMap);
  polyGpsTrail = L.polyline([], { color: '#38bdf8', weight: 2.5, opacity: 0.85 }).addTo(gpsMap);

  polyTurnManeuver = L.polyline([], { color: '#f59e0b', weight: 4.5, opacity: 0.95 }).addTo(gpsMap);
  polyCruiseLine = L.polyline([], { color: '#ec4899', weight: 4.0, opacity: 0.95 }).addTo(gpsMap);
  polyFinalApproach = L.polyline([], { color: '#10b981', weight: 4.0, opacity: 0.95 }).addTo(gpsMap);

  gpsMap.on('dragstart', () => {
    if (gpsAutoFollow) {
      gpsAutoFollow = false;
      const btn = document.getElementById('btnAutoFollow');
      if (btn) {
        btn.innerText = 'Auto-Zoom: OFF';
        btn.className = 'btn btn-secondary';
      }
    }
  });
}

function setGpsMapLayer(mode) {
  if (!gpsMap) return;
  const bSat = document.getElementById('btnLayerSat');
  const bOsm = document.getElementById('btnLayerOsm');
  if (mode === 'sat') {
    if (gpsMap.hasLayer(gpsLayerOsm)) gpsMap.removeLayer(gpsLayerOsm);
    if (!gpsMap.hasLayer(gpsLayerSat)) gpsLayerSat.addTo(gpsMap);
    if (bSat) bSat.className = 'btn btn-primary';
    if (bOsm) bOsm.className = 'btn btn-secondary';
  } else {
    if (gpsMap.hasLayer(gpsLayerSat)) gpsMap.removeLayer(gpsLayerSat);
    if (!gpsMap.hasLayer(gpsLayerOsm)) gpsLayerOsm.addTo(gpsMap);
    if (bSat) bSat.className = 'btn btn-secondary';
    if (bOsm) bOsm.className = 'btn btn-primary';
  }
}

function toggleGpsAutoFollow() {
  gpsAutoFollow = !gpsAutoFollow;
  const btn = document.getElementById('btnAutoFollow');
  if (btn) {
    btn.innerText = gpsAutoFollow ? 'Auto-Zoom: ON' : 'Auto-Zoom: OFF';
    btn.className = gpsAutoFollow ? 'btn btn-primary' : 'btn btn-secondary';
  }
  if (gpsAutoFollow) centerGpsMap();
}

function centerGpsMap() {
  if (!gpsMap || !lastGpsState) return;
  const g = lastGpsState;
  const hasRover = g.lat && Math.abs(g.lat) > 0.001;
  const hasHome = g.home_set && g.home_lat && Math.abs(g.home_lat) > 0.001;
  if (hasRover && hasHome) {
    const bounds = L.latLngBounds([[g.lat, g.lng], [g.home_lat, g.home_lng]]);
    if (polyTurnManeuver && polyTurnManeuver.getLatLngs().length > 1) {
      bounds.extend(polyTurnManeuver.getBounds());
    }
    gpsMap.fitBounds(bounds.pad(0.32), { maxZoom: 21 });
  } else if (hasRover) {
    gpsMap.setView([g.lat, g.lng], 20);
  }
}

function clearGpsTrail() {
  gpsTrailLatLngs = [];
  lockedRtlSim = null;
  lockedRtlTimeStr = '';
  if (polyGpsTrail) polyGpsTrail.setLatLngs([]);
  if (polyLockedRtl) polyLockedRtl.setLatLngs([]);
  const st = document.getElementById('manLockStatus');
  if (st) st.innerText = '';
  if (lastGpsState) updateGpsMapAndPlotter(lastGpsState, lastActState);
}

function lockCurrentRtlRoute(fromTrigger) {
  if (!lastGpsState || !lastGpsState.home_set) return;
  const g = lastGpsState;
  lockedRtlSim = simulateRtlTrajectory(
    g.lat, g.lng, g.heading || 0,
    g.home_lat, g.home_lng,
    currentRtlRadiusM, hullMinTurnRadiusM
  );
  const now = new Date();
  lockedRtlTimeStr = now.toTimeString().split(' ')[0];
  if (polyLockedRtl && lockedRtlSim.allLatLngs) {
    polyLockedRtl.setLatLngs(lockedRtlSim.allLatLngs);
  }
  const st = document.getElementById('manLockStatus');
  if (st) {
    st.innerText = (fromTrigger ? '★ Rota RTL Comandada às ' : '★ Rota Fixada às ') +
      lockedRtlTimeStr + ' (' + lockedRtlSim.totalDistM.toFixed(1) + ' m c/ curva)';
  }
  if (lastGpsState) updateGpsMapAndPlotter(lastGpsState, lastActState);
}

function updateGpsMapAndPlotter(g, act) {
  lastGpsState = g;
  lastActState = act || {};
  const modeStr = (act && act.motor_status_str) ? act.motor_status_str.toLowerCase() : 'idle';
  const isRtl = modeStr.includes('rtl');

  // Se acabou de entrar em modo RTL, fixa automaticamente a rota planeada de início de RTL
  if (isRtl && !lastMotorModeStr.includes('rtl') && g.home_set) {
    lockCurrentRtlRoute(true);
  }
  lastMotorModeStr = modeStr;

  const hasRover = g.lat && Math.abs(g.lat) > 0.001;
  const hasHome = g.home_set && g.home_lat && Math.abs(g.home_lat) > 0.001;

  // Guardar ponto no rasto GPS se moveu >= 0.35 m
  if (hasRover) {
    if (gpsTrailLatLngs.length === 0) {
      gpsTrailLatLngs.push([g.lat, g.lng]);
    } else {
      const prev = gpsTrailLatLngs[gpsTrailLatLngs.length - 1];
      const d = Math.hypot((g.lat - prev[0]) * 111320, (g.lng - prev[1]) * 85000);
      if (d >= 0.35) {
        gpsTrailLatLngs.push([g.lat, g.lng]);
        if (gpsTrailLatLngs.length > 250) gpsTrailLatLngs.shift();
      }
    }
  }

  // Simular trajetória cinemática atual (Manobra de Dar a Volta + Cruzeiro + Aproximação)
  let sim = null;
  if (hasRover && hasHome) {
    sim = simulateRtlTrajectory(
      g.lat, g.lng, g.heading || 0,
      g.home_lat, g.home_lng,
      currentRtlRadiusM, hullMinTurnRadiusM
    );
  }

  // Atualizar cartões de diagnóstico da Manobra
  const elTurn = document.getElementById('manTurnDir');
  const elRud = document.getElementById('manRudderThr');
  const elDist = document.getElementById('manTotalDist');
  const elEta = document.getElementById('manEta');

  if (!hasHome) {
    if (elTurn) { elTurn.innerText = 'Home não definido'; elTurn.style.color = 'var(--yellow)'; }
    if (elRud) elRud.innerText = 'Defina o Home (SET RTL)';
    if (elDist) elDist.innerText = '-- m';
    if (elEta) elEta.innerText = '-- s';
  } else if (sim && sim.alreadyAtHome) {
    if (elTurn) { elTurn.innerText = 'DENTRO DO RAIO HOME!'; elTurn.style.color = 'var(--green)'; }
    if (elRud) elRud.innerText = 'Leme 0% • Motor 0% (IDLE)';
    if (elDist) elDist.innerText = sim.initDistM.toFixed(1) + ' m (≤ ' + currentRtlRadiusM.toFixed(1) + ' m)';
    if (elEta) elEta.innerText = '0 s (Chegou)';
  } else if (sim) {
    const err = sim.initHeadingErr;
    const absErr = Math.abs(err);
    if (elTurn) {
      if (absErr <= 14) {
        elTurn.innerText = 'Proa Alinhada (' + (err >= 0 ? '+' : '') + err.toFixed(0) + '°) • Direto';
        elTurn.style.color = 'var(--green)';
      } else if (absErr >= 120) {
        const side = err < 0 ? 'Bombordo / Esq' : 'Estibordo / Dir';
        elTurn.innerText = 'Inversão 180° p/ ' + side + ' (' + (err >= 0 ? '+' : '') + err.toFixed(0) + '°)';
        elTurn.style.color = '#f59e0b';
      } else {
        const side = err < 0 ? 'Bombordo / Esq' : 'Estibordo / Dir';
        elTurn.innerText = 'Curva a ' + side + ' (' + (err >= 0 ? '+' : '') + err.toFixed(0) + '°)';
        elTurn.style.color = '#f59e0b';
      }
    }
    if (elRud) {
      const sideShort = sim.initRudder < -5 ? ' (Esq)' : (sim.initRudder > 5 ? ' (Dir)' : '');
      elRud.innerText = 'Leme ' + (sim.initRudder > 0 ? '+' : '') + sim.initRudder + '%' + sideShort +
        ' • Motor ' + sim.initThrottle + '%';
    }
    if (elDist) {
      elDist.innerText = sim.totalDistM.toFixed(1) + ' m (Curva: ' + sim.turnArcDistM.toFixed(1) +
        'm • Reta: ' + sim.initDistM.toFixed(1) + 'm)';
    }
    if (elEta) {
      elEta.innerText = '~' + Math.ceil(sim.totalTimeS) + ' s até ' + currentRtlRadiusM.toFixed(1) + ' m';
    }
  }

  // 1. Atualizar Mapa Leaflet
  initGpsMapIfNeeded(g.lat, g.lng);
  if (gpsMap && hasRover) {
    if (!markerRover) {
      markerRover = L.marker([g.lat, g.lng], { icon: createRoverBoatIcon(g.heading, isRtl), zIndexOffset: 500 }).addTo(gpsMap);
    } else {
      markerRover.setLatLng([g.lat, g.lng]);
      markerRover.setIcon(createRoverBoatIcon(g.heading, isRtl));
    }
    if (polyGpsTrail) polyGpsTrail.setLatLngs(gpsTrailLatLngs);

    if (hasHome) {
      if (!markerHome) {
        markerHome = L.marker([g.home_lat, g.home_lng], { icon: createHomePinIcon(), zIndexOffset: 400 }).addTo(gpsMap);
      } else {
        markerHome.setLatLng([g.home_lat, g.home_lng]);
      }
      if (!circleHomeArrival) {
        circleHomeArrival = L.circle([g.home_lat, g.home_lng], {
          radius: currentRtlRadiusM,
          color: '#10b981',
          weight: 2,
          fillColor: '#10b981',
          fillOpacity: 0.22
        }).addTo(gpsMap);
      } else {
        circleHomeArrival.setLatLng([g.home_lat, g.home_lng]);
        circleHomeArrival.setRadius(currentRtlRadiusM);
      }
      if (!circleHomeSlowdown) {
        circleHomeSlowdown = L.circle([g.home_lat, g.home_lng], {
          radius: 3.5,
          color: '#f59e0b',
          weight: 1.5,
          dashArray: '4,4',
          fillOpacity: 0.03
        }).addTo(gpsMap);
      } else {
        circleHomeSlowdown.setLatLng([g.home_lat, g.home_lng]);
      }

      if (polyDirectSight) {
        polyDirectSight.setLatLngs([[g.lat, g.lng], [g.home_lat, g.home_lng]]);
      }

      if (sim) {
        polyTurnManeuver.setLatLngs(sim.turnPts);
        polyCruiseLine.setLatLngs(sim.cruisePts);
        polyFinalApproach.setLatLngs(sim.approachPts);

        if (sim.turnAlignedPt && sim.turnArcDistM >= 0.4) {
          if (!markerTurnEnd) {
            markerTurnEnd = L.marker(sim.turnAlignedPt.latLng, { icon: createTurnEndIcon(), zIndexOffset: 350 }).addTo(gpsMap);
          } else {
            markerTurnEnd.setLatLng(sim.turnAlignedPt.latLng);
          }
        } else if (markerTurnEnd) {
          gpsMap.removeLayer(markerTurnEnd);
          markerTurnEnd = null;
        }
      }

      const nowMs = Date.now();
      if (gpsAutoFollow && (nowMs - lastAutoFitMs > 3000)) {
        lastAutoFitMs = nowMs;
        centerGpsMap();
      }
    } else {
      if (markerHome) { gpsMap.removeLayer(markerHome); markerHome = null; }
      if (circleHomeArrival) { gpsMap.removeLayer(circleHomeArrival); circleHomeArrival = null; }
      if (circleHomeSlowdown) { gpsMap.removeLayer(circleHomeSlowdown); circleHomeSlowdown = null; }
      if (markerTurnEnd) { gpsMap.removeLayer(markerTurnEnd); markerTurnEnd = null; }
      if (polyDirectSight) polyDirectSight.setLatLngs([]);
      if (polyTurnManeuver) polyTurnManeuver.setLatLngs([]);
      if (polyCruiseLine) polyCruiseLine.setLatLngs([]);
      if (polyFinalApproach) polyFinalApproach.setLatLngs([]);
    }
  }

  // 2. Desenhar Plotter Tático Métrico 2D (Canvas de Alta Nitidez)
  renderTacticalManeuverCanvas(g, sim, isRtl);
}

function renderTacticalManeuverCanvas(g, sim, isRtl) {
  const canvas = document.getElementById('tacticalManeuverCanvas');
  if (!canvas) return;
  const rect = canvas.getBoundingClientRect();
  const dpr = window.devicePixelRatio || 1;
  const w = Math.max(260, Math.floor(rect.width));
  const h = Math.max(240, Math.floor(rect.height));
  if (canvas.width !== w * dpr || canvas.height !== h * dpr) {
    canvas.width = w * dpr;
    canvas.height = h * dpr;
  }
  const ctx = canvas.getContext('2d');
  ctx.save();
  ctx.scale(dpr, dpr);

  // Fundo náutico escuro
  ctx.fillStyle = '#071022';
  ctx.fillRect(0, 0, w, h);

  const hasRover = g && g.lat && Math.abs(g.lat) > 0.001;
  const hasHome = g && g.home_set && g.home_lat && Math.abs(g.home_lat) > 0.001;

  // Coordenadas em metros relativas ao Home (Home = 0,0)
  let roverPos = { x: 0, y: 0 };
  if (hasRover && hasHome) {
    roverPos = latLngToMetersFromHome(g.lat, g.lng, g.home_lat, g.home_lng);
  }

  // Determinar bounding box em metros para auto-escala perfeita
  let minX = Math.min(0, roverPos.x) - 2.5;
  let maxX = Math.max(0, roverPos.x) + 2.5;
  let minY = Math.min(0, roverPos.y) - 2.5;
  let maxY = Math.max(0, roverPos.y) + 2.5;

  if (sim && sim.allPts) {
    sim.allPts.forEach(p => {
      if (p.x - 1.5 < minX) minX = p.x - 1.5;
      if (p.x + 1.5 > maxX) maxX = p.x + 1.5;
      if (p.y - 1.5 < minY) minY = p.y - 1.5;
      if (p.y + 1.5 > maxY) maxY = p.y + 1.5;
    });
  }

  const spanX = Math.max(7.0, maxX - minX);
  const spanY = Math.max(7.0, maxY - minY);
  const midX = (minX + maxX) * 0.5;
  const midY = (minY + maxY) * 0.5;
  const padPx = 34;
  const scale = Math.min((w - padPx * 2) / spanX, (h - padPx * 2) / spanY);

  function toScreen(mx, my) {
    return {
      px: w * 0.5 + (mx - midX) * scale,
      py: h * 0.5 - (my - midY) * scale
    };
  }

  // Grelha métrica automática
  const maxSpan = Math.max(spanX, spanY);
  const gridStepM = maxSpan <= 12 ? 1 : (maxSpan <= 25 ? 2 : (maxSpan <= 60 ? 5 : 10));
  ctx.strokeStyle = 'rgba(148, 163, 184, 0.11)';
  ctx.lineWidth = 1;

  const startGX = Math.floor((midX - w / (2 * scale)) / gridStepM) * gridStepM;
  const endGX = Math.ceil((midX + w / (2 * scale)) / gridStepM) * gridStepM;
  for (let gx = startGX; gx <= endGX; gx += gridStepM) {
    const p = toScreen(gx, 0);
    ctx.beginPath();
    ctx.moveTo(p.px, 0);
    ctx.lineTo(p.px, h);
    ctx.stroke();
  }
  const startGY = Math.floor((midY - h / (2 * scale)) / gridStepM) * gridStepM;
  const endGY = Math.ceil((midY + h / (2 * scale)) / gridStepM) * gridStepM;
  for (let gy = startGY; gy <= endGY; gy += gridStepM) {
    const p = toScreen(0, gy);
    ctx.beginPath();
    ctx.moveTo(0, p.py);
    ctx.lineTo(w, p.py);
    ctx.stroke();
  }

  // Rosa dos Ventos no canto superior direito
  ctx.fillStyle = 'rgba(15, 23, 42, 0.82)';
  ctx.beginPath();
  ctx.arc(w - 28, 28, 18, 0, Math.PI * 2);
  ctx.fill();
  ctx.strokeStyle = 'rgba(6, 182, 212, 0.4)';
  ctx.stroke();
  ctx.fillStyle = '#f8fafc';
  ctx.font = 'bold 10px sans-serif';
  ctx.textAlign = 'center';
  ctx.fillText('N', w - 28, 18);
  ctx.fillStyle = '#06b6d4';
  ctx.beginPath();
  ctx.moveTo(w - 28, 20);
  ctx.lineTo(w - 24, 32);
  ctx.lineTo(w - 28, 29);
  ctx.lineTo(w - 32, 32);
  ctx.closePath();
  ctx.fill();

  // Barra de escala métrica no canto inferior esquerdo
  const barPx = gridStepM * scale;
  ctx.fillStyle = 'rgba(15, 23, 42, 0.85)';
  ctx.fillRect(10, h - 28, Math.max(58, barPx + 20), 20);
  ctx.strokeStyle = '#38bdf8';
  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.moveTo(18, h - 15);
  ctx.lineTo(18 + barPx, h - 15);
  ctx.moveTo(18, h - 19);
  ctx.lineTo(18, h - 11);
  ctx.moveTo(18 + barPx, h - 19);
  ctx.lineTo(18 + barPx, h - 11);
  ctx.stroke();
  ctx.fillStyle = '#e2e8f0';
  ctx.font = 'bold 10px monospace';
  ctx.textAlign = 'left';
  ctx.fillText(gridStepM + ' m', 22 + barPx * 0.25, h - 18);

  if (hasHome) {
    const homeScr = toScreen(0, 0);

    // Anel de Desaceleração (3.5 m)
    ctx.save();
    ctx.strokeStyle = 'rgba(245, 158, 11, 0.45)';
    ctx.lineWidth = 1.5;
    ctx.setLineDash([5, 5]);
    ctx.beginPath();
    ctx.arc(homeScr.px, homeScr.py, 3.5 * scale, 0, Math.PI * 2);
    ctx.stroke();
    ctx.restore();

    // Anel de Chegada RTL (currentRtlRadiusM)
    ctx.save();
    ctx.fillStyle = 'rgba(16, 185, 129, 0.16)';
    ctx.strokeStyle = '#10b981';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.arc(homeScr.px, homeScr.py, currentRtlRadiusM * scale, 0, Math.PI * 2);
    ctx.fill();
    ctx.stroke();
    ctx.restore();

    // Linha de Visada Direta Rover -> Home
    const rovScr = toScreen(roverPos.x, roverPos.y);
    ctx.save();
    ctx.strokeStyle = 'rgba(148, 163, 184, 0.35)';
    ctx.lineWidth = 1.2;
    ctx.setLineDash([4, 6]);
    ctx.beginPath();
    ctx.moveTo(rovScr.px, rovScr.py);
    ctx.lineTo(homeScr.px, homeScr.py);
    ctx.stroke();
    ctx.restore();

    // Rota RTL Comandada (Fixada)
    if (lockedRtlSim && lockedRtlSim.allPts && lockedRtlSim.allPts.length > 1) {
      ctx.save();
      ctx.strokeStyle = 'rgba(168, 85, 247, 0.75)';
      ctx.lineWidth = 2.2;
      ctx.setLineDash([6, 5]);
      ctx.beginPath();
      lockedRtlSim.allPts.forEach((pt, idx) => {
        const s = toScreen(pt.x, pt.y);
        if (idx === 0) ctx.moveTo(s.px, s.py);
        else ctx.lineTo(s.px, s.py);
      });
      ctx.stroke();
      ctx.restore();
    }

    // Rasto GPS Real na água
    if (gpsTrailLatLngs.length > 1) {
      ctx.save();
      ctx.strokeStyle = '#38bdf8';
      ctx.lineWidth = 2;
      ctx.beginPath();
      gpsTrailLatLngs.forEach((ll, idx) => {
        const m = latLngToMetersFromHome(ll[0], ll[1], g.home_lat, g.home_lng);
        const s = toScreen(m.x, m.y);
        if (idx === 0) ctx.moveTo(s.px, s.py);
        else ctx.lineTo(s.px, s.py);
      });
      ctx.stroke();
      ctx.restore();
    }

    // Desenhar Trajetória Simulada por Fases (1: Curva Laranja, 2: Cruzeiro Magenta, 3: Aproximação Verde)
    if (sim && sim.allPts && sim.allPts.length > 1) {
      for (let i = 1; i < sim.allPts.length; i++) {
        const pPrev = sim.allPts[i - 1];
        const pCurr = sim.allPts[i];
        const s0 = toScreen(pPrev.x, pPrev.y);
        const s1 = toScreen(pCurr.x, pCurr.y);

        ctx.strokeStyle = (pCurr.phase === 'turn') ? '#f59e0b' : ((pCurr.phase === 'cruise') ? '#ec4899' : '#10b981');
        ctx.lineWidth = (pCurr.phase === 'turn') ? 3.8 : 3.2;
        ctx.beginPath();
        ctx.moveTo(s0.px, s0.py);
        ctx.lineTo(s1.px, s1.py);
        ctx.stroke();

        // Setas direcionais ao longo da curva e da reta
        if (i % 7 === 0 || i === Math.floor(sim.allPts.length * 0.5)) {
          const ang = Math.atan2(s1.py - s0.py, s1.px - s0.px);
          ctx.fillStyle = ctx.strokeStyle;
          ctx.beginPath();
          ctx.moveTo(s1.px + Math.cos(ang) * 4, s1.py + Math.sin(ang) * 4);
          ctx.lineTo(s1.px - Math.cos(ang - 0.55) * 7, s1.py - Math.sin(ang - 0.55) * 7);
          ctx.lineTo(s1.px - Math.cos(ang + 0.55) * 7, s1.py - Math.sin(ang + 0.55) * 7);
          ctx.closePath();
          ctx.fill();
        }
      }

      // Marcador do Ponto "Proa Alinhada (Fim da Curva)"
      if (sim.turnAlignedPt && sim.turnArcDistM >= 0.35) {
        const tap = toScreen(sim.turnAlignedPt.x, sim.turnAlignedPt.y);
        ctx.fillStyle = '#f59e0b';
        ctx.strokeStyle = '#ffffff';
        ctx.lineWidth = 1.5;
        ctx.beginPath();
        ctx.arc(tap.px, tap.py, 4.5, 0, Math.PI * 2);
        ctx.fill();
        ctx.stroke();

        ctx.fillStyle = '#fde68a';
        ctx.font = 'bold 10px sans-serif';
        ctx.textAlign = 'left';
        ctx.fillText('↺ Fim da Volta (' + sim.turnArcDistM.toFixed(1) + 'm)', tap.px + 7, tap.py + 3);
      }
    }

    // Ícone HOME no centro (0,0)
    ctx.fillStyle = '#10b981';
    ctx.strokeStyle = '#ffffff';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.arc(homeScr.px, homeScr.py, 7, 0, Math.PI * 2);
    ctx.fill();
    ctx.stroke();
    ctx.fillStyle = '#a7f3d0';
    ctx.font = 'bold 11px sans-serif';
    ctx.textAlign = 'center';
    ctx.fillText('HOME (' + currentRtlRadiusM.toFixed(1) + 'm)', homeScr.px, homeScr.py - 11);
  }

  // Desenhar Silhueta do Rover + Pá do Leme na Popa
  if (hasRover) {
    const rovScr = toScreen(roverPos.x, roverPos.y);
    const hdgRad = ((g.heading || 0) * Math.PI) / 180;
    const rudPct = sim ? sim.initRudder : 0;
    const rudDeflectRad = -(rudPct / 100.0) * 0.65; // Pá do leme deflectida na popa

    ctx.save();
    ctx.translate(rovScr.px, rovScr.py);
    ctx.rotate(hdgRad);

    // Linha laser de proa atual
    ctx.strokeStyle = 'rgba(251, 191, 36, 0.55)';
    ctx.lineWidth = 1.4;
    ctx.setLineDash([3, 3]);
    ctx.beginPath();
    ctx.moveTo(0, -14);
    ctx.lineTo(0, -42);
    ctx.stroke();
    ctx.setLineDash([]);

    // Pá do Leme na popa (mostra visualmente para que lado o leme está virado!)
    ctx.save();
    ctx.translate(0, 11);
    ctx.rotate(rudDeflectRad);
    ctx.strokeStyle = '#f59e0b';
    ctx.lineWidth = 3.2;
    ctx.lineCap = 'round';
    ctx.beginPath();
    ctx.moveTo(0, 0);
    ctx.lineTo(0, 11);
    ctx.stroke();
    ctx.restore();

    // Casco do Rover
    ctx.fillStyle = isRtl ? '#ec4899' : '#06b6d4';
    ctx.strokeStyle = '#ffffff';
    ctx.lineWidth = 1.8;
    ctx.beginPath();
    ctx.moveTo(0, -14);
    ctx.lineTo(9, 11);
    ctx.lineTo(0, 8);
    ctx.lineTo(-9, 11);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();

    ctx.restore();

    // Etiqueta do Rover
    ctx.fillStyle = '#f8fafc';
    ctx.font = 'bold 10px sans-serif';
    ctx.textAlign = 'center';
    ctx.fillText('ROVER (' + (g.heading || 0).toFixed(0) + '°)', rovScr.px, rovScr.py + 26);
  }

  if (!hasHome) {
    ctx.fillStyle = 'rgba(245, 158, 11, 0.9)';
    ctx.font = 'bold 12px sans-serif';
    ctx.textAlign = 'center';
    ctx.fillText('Defina o Ponto Home (SET RTL) para plotar a manobra de volta e a rota', w * 0.5, 24);
  }

  ctx.restore();
}
</script>
"""

# Battery Page
BATTERY_CONTENT = """
<div class="card">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
    <span><i class="fa-solid fa-battery-full"></i> Monitorização APM Power Module (28V / 90A)</span>
    <span id="saveStatusBadge" class="badge" style="display:none;background:rgba(16,185,129,0.2);color:var(--green);border:1px solid var(--green);">
      <i class="fa-solid fa-check"></i> Gravado
    </span>
  </div>

  <!-- Selector de Tipo de Bateria (3S / 4S / 6S) e Capacidade -->
  <div style="margin: 12px 0 20px 0; background: rgba(0,0,0,0.25); padding: 14px; border-radius: 10px; border: 1px solid var(--card-border);">
    <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:10px; flex-wrap:wrap; gap:6px;">
      <span class="stat-label" style="font-weight:600;color:var(--text);font-size:0.9rem;">
        <i class="fa-solid fa-sliders"></i> Configuração da Bateria LiPo:
      </span>
      <span id="battSpecs" style="font-size:0.8rem;color:var(--primary);font-weight:600;">4S LiPo &bull; 13.2V min &bull; 16.8V max</span>
    </div>
    <div style="display:grid; grid-template-columns: repeat(3, 1fr); gap: 10px; margin-bottom: 12px;">
      <button type="button" class="batt-type-btn" id="btn3S" onclick="selectBattery(3)">
        <span style="font-size:1.1rem;display:flex;align-items:center;gap:6px;"><i class="fa-solid fa-battery-half"></i> 3S LiPo</span>
        <span class="sub">11.1V Nom &bull; 12.6V Max</span>
      </button>
      <button type="button" class="batt-type-btn active" id="btn4S" onclick="selectBattery(4)">
        <span style="font-size:1.1rem;display:flex;align-items:center;gap:6px;"><i class="fa-solid fa-battery-three-quarters"></i> 4S LiPo</span>
        <span class="sub">14.8V Nom &bull; 16.8V Max</span>
      </button>
      <button type="button" class="batt-type-btn" id="btn6S" onclick="selectBattery(6)">
        <span style="font-size:1.1rem;display:flex;align-items:center;gap:6px;"><i class="fa-solid fa-battery-full"></i> 6S LiPo</span>
        <span class="sub">22.2V Nom &bull; 25.2V Max</span>
      </button>
    </div>

    <!-- Capacidade Nominal e Ações de Bateria -->
    <div style="display:flex; align-items:center; justify-content:space-between; flex-wrap:wrap; gap:12px; padding-top:12px; border-top:1px solid rgba(255,255,255,0.08);">
      <div style="display:flex; align-items:center; gap:8px; flex-wrap:wrap;">
        <label for="batCapacityInput" style="font-size:0.85rem;color:var(--muted);font-weight:600;">Capacidade Nominal:</label>
        <div style="display:flex; align-items:center; gap:6px;">
          <input type="number" id="batCapacityInput" min="500" max="50000" step="50" value="2650"
                 style="width:110px; padding:6px 10px; background:rgba(15,23,42,0.8); border:1px solid var(--card-border); border-radius:6px; color:var(--text); font-weight:600; text-align:right;">
          <span style="font-size:0.85rem;color:var(--muted);">mAh</span>
          <button type="button" class="btn btn-secondary" onclick="saveCapacity()" style="padding:6px 12px; font-size:0.8rem;">
            <i class="fa-solid fa-floppy-disk"></i> Guardar
          </button>
        </div>
      </div>
      <div>
        <button type="button" onclick="resetConsumedCounter()" title="Repor contador de mAh quando carregar/trocar a bateria"
                style="padding:6px 12px; font-size:0.8rem; border:1px solid var(--primary); color:var(--primary); background:transparent; border-radius:6px; cursor:pointer;">
          <i class="fa-solid fa-rotate-left"></i> Bateria Nova (Zerar mAh)
        </button>
      </div>
    </div>
  </div>

  <div style="text-align:center;padding:12px 0;">
    <div style="font-size:3.5rem;font-weight:800;color:var(--green);" id="batPct">--%</div>
    <div class="progress-bg" style="max-width:400px;margin:0 auto;">
      <div id="batBar" class="progress-bar" style="width:0%;background:var(--green);"></div>
    </div>
  </div>

  <div class="grid-4" style="grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));">
    <div class="stat-box">
      <div class="stat-label">Tensão Total</div>
      <div class="stat-value" id="vTotVal" style="color:var(--text);">-- V</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Média p/ Célula</div>
      <div class="stat-value" id="vCellVal" style="color:var(--primary);">-- V/cel</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Corrente Atual</div>
      <div class="stat-value" id="currVal" style="color:var(--text);">-- A</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Consumo Total</div>
      <div class="stat-value" id="consVal" style="color:var(--yellow);">-- mAh</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Carga Restante</div>
      <div class="stat-value" id="remVal" style="color:var(--green);">-- mAh</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Autonomia Estimada</div>
      <div class="stat-value" id="autVal" style="color:var(--primary);">--</div>
    </div>
  </div>

  <!-- Distribuição Dinâmica de Células (3, 4 ou 6) -->
  <div style="margin-top:20px;">
    <div class="stat-label" id="cellsTitle" style="margin-bottom:8px;">Distribuição Estimada de Tensão (<span id="cellsCountLabel">4S</span> LiPo):</div>
    <div id="cellsGrid" style="display:grid; grid-template-columns: repeat(auto-fit, minmax(110px, 1fr)); gap:10px;">
    </div>
  </div>
</div>

<script>
let currentCells = 4;
let lastKnownAvg = 0;

function updateBatteryUI(cells) {
  currentCells = cells;
  [3, 4, 6].forEach(c => {
    const btn = document.getElementById('btn' + c + 'S');
    if (btn) {
      if (c === cells) btn.classList.add('active');
      else btn.classList.remove('active');
    }
  });

  const specsEl = document.getElementById('battSpecs');
  if (specsEl) {
    if (cells === 3) specsEl.innerText = '3S LiPo • 9.9V min • 12.6V max';
    else if (cells === 4) specsEl.innerText = '4S LiPo • 13.2V min • 16.8V max';
    else if (cells === 6) specsEl.innerText = '6S LiPo • 19.8V min • 25.2V max';
  }

  const lbl = document.getElementById('cellsCountLabel');
  if (lbl) lbl.innerText = cells + 'S';

  renderCellsGrid(cells, lastKnownAvg);
}

function renderCellsGrid(cells, avgV) {
  const grid = document.getElementById('cellsGrid');
  if (!grid) return;
  let html = '';
  for (let i = 1; i <= cells; i++) {
    html += `
      <div class="stat-box" style="text-align:center;padding:10px 8px;">
        <div class="stat-label" style="font-size:0.75rem;"><i class="fa-solid fa-bolt"></i> Célula ${i}</div>
        <div class="stat-value cell-v" style="font-size:1.15rem;color:var(--primary);margin-top:4px;">${avgV > 0 ? avgV.toFixed(2) + ' V' : '-- V'}</div>
      </div>
    `;
  }
  grid.innerHTML = html;
}

function showSaveBadge() {
  const badge = document.getElementById('saveStatusBadge');
  if (badge) {
    badge.style.display = 'inline-flex';
    setTimeout(() => { badge.style.display = 'none'; }, 2500);
  }
}

function selectBattery(cells) {
  updateBatteryUI(cells);
  fetch('/api/battery/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ cells: cells })
  })
  .then(r => r.json())
  .then(res => showSaveBadge())
  .catch(err => console.error('Erro ao guardar config de bateria:', err));
}

function saveCapacity() {
  const cap = parseInt(document.getElementById('batCapacityInput').value, 10);
  if (isNaN(cap) || cap < 500 || cap > 50000) {
    alert('Introduza um valor válido de capacidade entre 500 e 50000 mAh.');
    return;
  }
  fetch('/api/battery/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ capacity_mah: cap })
  })
  .then(r => r.json())
  .then(res => showSaveBadge())
  .catch(err => console.error('Erro ao guardar capacidade:', err));
}

function resetConsumedCounter() {
  if (!confirm('Deseja repor a zero o contador de mAh consumidos para a nova bateria?')) return;
  fetch('/api/battery/reset', { method: 'POST' })
    .then(r => r.json())
    .then(res => showSaveBadge())
    .catch(err => console.error(err));
}

// Obter configuração inicial de células e capacidade
fetch('/api/battery/config')
  .then(r => r.json())
  .then(data => {
    if (data.cells) updateBatteryUI(data.cells);
    else updateBatteryUI(4);
    if (data.capacity_mah) {
      const inp = document.getElementById('batCapacityInput');
      if (inp) inp.value = data.capacity_mah;
    }
  })
  .catch(() => updateBatteryUI(4));

setInterval(() => {
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      const b = data.battery;
      if (!b) return;
      const p = b.pct || 0;
      const v = b.voltage || 0;
      const vc = b.cell_avg || 0;
      const cap = b.capacity_mah || 2650;
      const rem = (b.remaining_mah !== undefined) ? b.remaining_mah : Math.max(0, cap - (b.consumed_mah || 0));
      const hrs = b.autonomy_hrs;
      lastKnownAvg = vc;
      
      if (b.cells && b.cells !== currentCells) {
        updateBatteryUI(b.cells);
      }

      const col = p < 25 ? 'var(--red)' : (p < 50 ? 'var(--yellow)' : 'var(--green)');
      document.getElementById('batPct').innerText = p + '%';
      document.getElementById('batPct').style.color = col;
      document.getElementById('batBar').style.width = p + '%';
      document.getElementById('batBar').style.background = col;
      document.getElementById('vTotVal').innerText = v.toFixed(2) + ' V';
      document.getElementById('vCellVal').innerText = vc.toFixed(2) + ' V/cel';
      document.getElementById('currVal').innerText = (b.current_a || 0).toFixed(2) + ' A';
      document.getElementById('consVal').innerText = (b.consumed_mah || 0).toFixed(0) + ' mAh';
      document.getElementById('remVal').innerText = rem.toFixed(0) + ' / ' + cap + ' mAh';

      const autEl = document.getElementById('autVal');
      if (autEl) {
        if (hrs !== undefined && hrs > 0) {
          const h = Math.floor(hrs);
          const m = Math.round((hrs - h) * 60);
          autEl.innerText = '~' + h + 'h ' + (m < 10 ? '0' : '') + m + 'm';
          autEl.style.color = (hrs < 0.5) ? 'var(--red)' : ((hrs < 1.0) ? 'var(--yellow)' : 'var(--green)');
        } else {
          autEl.innerText = ((b.current_a || 0) > 0.05) ? '< 1 min' : 'Standby / Parado';
          autEl.style.color = 'var(--muted)';
        }
      }

      document.querySelectorAll('.cell-v').forEach(el => el.innerText = vc.toFixed(2) + ' V');
    }).catch(() => {});
}, 1000);
</script>
"""

# Control Page
CONTROL_CONTENT = """
<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-gamepad"></i> Painel de Controlo Direto da Boia</span>
  </div>
  <div class="grid-4" style="margin-bottom:16px;">
    <div class="stat-box">
      <div class="stat-label">Modo Motor</div>
      <div class="stat-value" id="curMotor" style="color:var(--yellow);font-size:1.1rem;">idle</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Estado Âncora</div>
      <div class="stat-value" id="curAnchor" style="color:var(--primary);font-size:1.1rem;">recolhida</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Profundidade</div>
      <div class="stat-value" id="curDepth">0.0 m</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Cremalheira</div>
      <div class="stat-value" id="curRack" style="color:var(--green);font-size:1.1rem;">TRAVADA</div>
    </div>
  </div>
</div>

<div class="card">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
    <span><i class="fa-solid fa-gamepad"></i> Motor Principal (ESC), Leme & Joystick 2D</span>
    <span id="joyLiveBadge" class="badge" style="background:#1e293b;border:1px solid #334155;color:var(--muted);font-size:0.85rem;">Joystick: CENTRADO (0%)</span>
  </div>
  <div style="display:grid;grid-template-columns:1fr auto;gap:24px;align-items:center;">
    <div>
      <div style="margin-bottom:16px;">
        <div class="stat-label">Aceleração ESC (Motor): <span id="thrVal" style="font-size:1.1rem;font-weight:700;color:var(--primary);">0%</span></div>
        <input type="range" id="throttleSlider" min="-100" max="100" value="0" class="slider" oninput="updateSliders()" onchange="isUserDraggingThr=false;sendActuators()" onmousedown="isUserDraggingThr=true" ontouchstart="isUserDraggingThr=true" onmouseup="isUserDraggingThr=false" ontouchend="isUserDraggingThr=false">
        <div class="btn-group" style="margin-top:10px;">
          <button type="button" onclick="setThrottle(0)" class="btn btn-secondary">0% (Stop)</button>
          <button type="button" onclick="setThrottle(25)" class="btn btn-secondary">+25%</button>
          <button type="button" onclick="setThrottle(50)" class="btn btn-secondary">+50%</button>
          <button type="button" onclick="setThrottle(100)" class="btn btn-primary">+100%</button>
          <button type="button" onclick="setThrottle(-50)" class="btn btn-secondary">-50% (Ré)</button>
        </div>
      </div>

      <div>
        <div class="stat-label">Ângulo do Leme (Direção): <span id="rudVal" style="font-size:1.1rem;font-weight:700;color:var(--primary);">0%</span></div>
        <input type="range" id="rudderSlider" min="-100" max="100" value="0" class="slider" oninput="updateSliders()" onchange="isUserDraggingRud=false;sendActuators()" onmousedown="isUserDraggingRud=true" ontouchstart="isUserDraggingRud=true" onmouseup="isUserDraggingRud=false" ontouchend="isUserDraggingRud=false">
        <div class="btn-group" style="margin-top:10px;">
          <button type="button" onclick="setRudder(-75)" class="btn btn-secondary"><i class="fa-solid fa-arrow-left"></i> Bombordo (-75%)</button>
          <button type="button" onclick="setRudder(0)" class="btn btn-secondary"><i class="fa-solid fa-compass"></i> Centro (0%)</button>
          <button type="button" onclick="setRudder(75)" class="btn btn-secondary">Estibordo (+75%) <i class="fa-solid fa-arrow-right"></i></button>
        </div>
      </div>
    </div>

    <div style="display:flex;flex-direction:column;align-items:center;background:#0b1120;border:1px solid #1e293b;border-radius:12px;padding:16px;">
      <div style="font-size:0.8rem;font-weight:700;color:var(--muted);margin-bottom:8px;text-transform:uppercase;letter-spacing:0.5px;">Deflexão Joystick 2D</div>
      <canvas id="joyCanvas" width="180" height="180" style="background:#030712;border-radius:50%;border:2px solid #1e293b;cursor:crosshair;touch-action:none;"></canvas>
      <div style="font-size:0.75rem;color:var(--muted);margin-top:8px;">Arrasta ou move o stick físico</div>
    </div>
  </div>
</div>

<div class="card" style="border:1px solid #0284c7;">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;">
    <span><i class="fa-solid fa-compass-drafting"></i> Contador de Cabo da Âncora (Sensor Hall DRV5032 - GPIO 20)</span>
    <span id="anchorLimitBadge" class="badge" style="background:#1e293b;border:1px solid #334155;color:var(--muted);font-size:0.85rem;">Fim de Curso: LIVRE</span>
  </div>
  
  <div class="grid-4" style="margin-bottom:14px;">
    <div class="stat-box">
      <div class="stat-label">Cabo Desenrolado</div>
      <div class="stat-value" id="hallDepthVal" style="color:var(--primary);font-size:1.4rem;font-weight:700;">0.00 m</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Voltas do Tambor</div>
      <div class="stat-value" id="hallRevsVal" style="color:#38bdf8;font-size:1.4rem;font-weight:700;">0.00</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Total de Pulsos</div>
      <div class="stat-value" id="hallPulsesVal" style="font-size:1.4rem;font-weight:700;">0</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Perímetro / Volta</div>
      <div class="stat-value" id="hallCircVal" style="color:var(--yellow);font-size:1.2rem;font-weight:600;">9.4 cm</div>
    </div>
  </div>

  <div class="btn-group">
    <button type="button" onclick="zeroAnchorCounter()" class="btn btn-secondary" style="background:#0284c7;color:#fff;padding:10px 18px;"><i class="fa-solid fa-rotate-left"></i> Zerar Contador (0.0 m)</button>
  </div>
</div>

<div class="card">
  <div class="card-title"><i class="fa-solid fa-anchor"></i> Guincho da Âncora &amp; Travão da Cremalheira</div>
  <div class="btn-group">
    <button type="button" onclick="sendAction(3)" class="btn btn-primary"><i class="fa-solid fa-anchor"></i> Lançar Âncora (Auto-Trancar)</button>
    <button type="button" onclick="sendAction(17)" class="btn btn-secondary" style="background:#d97706;color:#fff;"><i class="fa-solid fa-lock-open"></i> Libertar (Sem Sensor)</button>
    <button type="button" onclick="sendAction(16)" class="btn btn-primary" style="background:#059669;color:#fff;"><i class="fa-solid fa-lock"></i> Trancar Cremalheira (Encosto)</button>
    <button type="button" onclick="sendAction(4)" class="btn btn-primary"><i class="fa-solid fa-arrow-up"></i> Recolher Âncora (Guincho)</button>
    <button type="button" onclick="sendAction(5)" class="btn btn-secondary"><i class="fa-solid fa-stop"></i> Parar Guincho</button>
    <button type="button" onclick="sendAction(6)" class="btn btn-secondary"><i class="fa-solid fa-rotate"></i> Alternar Travão Cremalheira</button>
    <button type="button" onclick="sendAction(13)" class="btn btn-secondary" style="background:#475569;color:#fff;"><i class="fa-solid fa-feather"></i> Relaxar Servo</button>
  </div>
</div>

<div class="card">
  <div class="card-title"><i class="fa-solid fa-sliders"></i> Modos de Operação & Paragem Imediata</div>
  <div class="btn-group">
    <button type="button" onclick="sendAction(1)" class="btn" style="background:#0284c7;color:#fff;"><i class="fa-solid fa-location-dot"></i> Hold Station (GPS)</button>
    <button type="button" onclick="sendAction(7)" class="btn" style="background:#7c3aed;color:#fff;"><i class="fa-solid fa-house"></i> Return to Launch (RTL)</button>
    <button type="button" onclick="sendAction(10)" class="btn btn-secondary"><i class="fa-solid fa-gamepad"></i> Modo Manual</button>
    <button type="button" onclick="sendAction(8)" class="btn" style="background:var(--yellow);color:#0f172a;"><i class="fa-solid fa-bell"></i> Alarme Sonoro / Strobe</button>
    <button type="button" onclick="sendEmergencyStop()" class="btn btn-danger" style="font-size:1rem;padding:12px 24px;"><i class="fa-solid fa-hand"></i> PARAGEM DE EMERGÊNCIA</button>
  </div>
</div>

<script>
let isUserDraggingThr = false;
let isUserDraggingRud = false;
let isUserDraggingPad = false;
let curThr = 0;
let curRud = 0;

const joyCanvas = document.getElementById('joyCanvas');
const joyCtx = joyCanvas ? joyCanvas.getContext('2d') : null;

function drawJoystickPad(thr, rud) {
  if (!joyCtx || !joyCanvas) return;
  const w = joyCanvas.width;
  const h = joyCanvas.height;
  const cx = w / 2;
  const cy = h / 2;
  const r = (w / 2) - 12;

  joyCtx.clearRect(0, 0, w, h);

  // Outer circular area
  joyCtx.beginPath();
  joyCtx.arc(cx, cy, r, 0, Math.PI * 2);
  joyCtx.fillStyle = '#0f172a';
  joyCtx.fill();
  joyCtx.strokeStyle = '#334155';
  joyCtx.lineWidth = 2;
  joyCtx.stroke();

  // Deadband zone
  joyCtx.beginPath();
  joyCtx.arc(cx, cy, r * 0.15, 0, Math.PI * 2);
  joyCtx.strokeStyle = 'rgba(51,65,85,0.6)';
  joyCtx.lineWidth = 1;
  joyCtx.stroke();

  // Crosshairs
  joyCtx.strokeStyle = '#1e293b';
  joyCtx.beginPath();
  joyCtx.moveTo(cx, 12);
  joyCtx.lineTo(cx, h - 12);
  joyCtx.moveTo(12, cy);
  joyCtx.lineTo(w - 12, cy);
  joyCtx.stroke();

  // Labels
  joyCtx.fillStyle = '#64748b';
  joyCtx.font = '10px sans-serif';
  joyCtx.textAlign = 'center';
  joyCtx.fillText('FRENTE', cx, 20);
  joyCtx.fillText('RÉ', cx, h - 12);
  joyCtx.fillText('BOM', 22, cy + 4);
  joyCtx.fillText('EST', w - 22, cy + 4);

  // Puck Position: rud (-100..100) -> X, thr (-100..100) -> Y (inverted)
  const puckX = cx + (rud / 100.0) * (r - 16);
  const puckY = cy - (thr / 100.0) * (r - 16);

  // Line from center
  joyCtx.beginPath();
  joyCtx.moveTo(cx, cy);
  joyCtx.lineTo(puckX, puckY);
  joyCtx.strokeStyle = (thr !== 0 || rud !== 0) ? 'rgba(6,182,212,0.6)' : 'rgba(100,116,139,0.2)';
  joyCtx.lineWidth = 3;
  joyCtx.stroke();

  // Puck circle
  joyCtx.beginPath();
  joyCtx.arc(puckX, puckY, 13, 0, Math.PI * 2);
  joyCtx.fillStyle = (thr !== 0 || rud !== 0) ? '#06b6d4' : '#64748b';
  joyCtx.fill();
  joyCtx.strokeStyle = '#ffffff';
  joyCtx.lineWidth = 2;
  joyCtx.stroke();

  joyCtx.beginPath();
  joyCtx.arc(puckX, puckY, 3, 0, Math.PI * 2);
  joyCtx.fillStyle = '#ffffff';
  joyCtx.fill();
}

let _roverSliderTimer = null;
function updateSliders() {
  const t = parseInt(document.getElementById('throttleSlider').value) || 0;
  const r = parseInt(document.getElementById('rudderSlider').value) || 0;
  document.getElementById('thrVal').innerText = t + '%';
  document.getElementById('rudVal').innerText = r + '%';
  drawJoystickPad(t, r);
  updateJoyBadge(t, r);
  if (_roverSliderTimer) clearTimeout(_roverSliderTimer);
  _roverSliderTimer = setTimeout(() => { sendActuators(); }, 120);
}

function updateJoyBadge(t, r) {
  const badge = document.getElementById('joyLiveBadge');
  if (badge) {
    if (t !== 0 || r !== 0) {
      badge.innerText = `Joystick: ATIVO (T:${t>0?'+':''}${t}% | R:${r>0?'+':''}${r}%)`;
      badge.style.background = '#059669';
      badge.style.color = '#fff';
    } else {
      badge.innerText = 'Joystick: CENTRADO (0%)';
      badge.style.background = '#1e293b';
      badge.style.color = 'var(--muted)';
    }
  }
}

function setThrottle(v) {
  isUserDraggingThr = false;
  document.getElementById('throttleSlider').value = v;
  updateSliders();
  sendActuators();
}

function setRudder(v) {
  isUserDraggingRud = false;
  document.getElementById('rudderSlider').value = v;
  updateSliders();
  sendActuators();
}

function sendActuators() {
  const t = parseInt(document.getElementById('throttleSlider').value) || 0;
  const r = parseInt(document.getElementById('rudderSlider').value) || 0;
  fetch('/api/control/actuator', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ throttle: t, rudder: r })
  });
}

function sendAction(a) {
  fetch('/api/control/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action: a })
  })
  .then(r => r.json())
  .then(res => showToast(res.msg));
}

function zeroAnchorCounter() {
  sendAction(15);
}

function sendEmergencyStop() {
  if (typeof _roverSliderTimer !== 'undefined' && _roverSliderTimer) {
    clearTimeout(_roverSliderTimer);
    _roverSliderTimer = null;
  }
  isUserDraggingThr = false;
  isUserDraggingRud = false;
  curThr = 0;
  curRud = 0;
  const thr = document.getElementById('throttleSlider');
  const rud = document.getElementById('rudderSlider');
  if (thr) thr.value = 0;
  if (rud) rud.value = 0;
  const tv = document.getElementById('thrVal');
  const rv = document.getElementById('rudVal');
  if (tv) tv.innerText = '0%';
  if (rv) rv.innerText = '0%';
  if (typeof drawJoystickPad === 'function') drawJoystickPad(0, 0);
  if (typeof updateJoyBadge === 'function') updateJoyBadge(0, 0);
  sendAction(2);
}

// Interatividade no Canvas 2D
if (joyCanvas) {
  function handlePointer(e) {
    const rect = joyCanvas.getBoundingClientRect();
    const clientX = e.touches ? e.touches[0].clientX : e.clientX;
    const clientY = e.touches ? e.touches[0].clientY : e.clientY;
    const cx = rect.width / 2;
    const cy = rect.height / 2;
    const dx = clientX - rect.left - cx;
    const dy = clientY - rect.top - cy;
    const maxR = (rect.width / 2) - 12;

    let rud = Math.round(Math.max(-100, Math.min(100, (dx / maxR) * 100)));
    let thr = Math.round(Math.max(-100, Math.min(100, (-dy / maxR) * 100)));

    curRud = rud;
    curThr = thr;
    document.getElementById('throttleSlider').value = thr;
    document.getElementById('rudderSlider').value = rud;
    updateSliders();
    sendActuators();
  }

  joyCanvas.addEventListener('mousedown', (e) => {
    isUserDraggingPad = true;
    handlePointer(e);
  });
  window.addEventListener('mousemove', (e) => {
    if (isUserDraggingPad) handlePointer(e);
  });
  window.addEventListener('mouseup', () => {
    if (isUserDraggingPad) {
      isUserDraggingPad = false;
      curRud = 0;
      curThr = 0;
      document.getElementById('throttleSlider').value = 0;
      document.getElementById('rudderSlider').value = 0;
      updateSliders();
      sendActuators();
    }
  });

  joyCanvas.addEventListener('touchstart', (e) => {
    isUserDraggingPad = true;
    handlePointer(e);
    e.preventDefault();
  }, { passive: false });
  joyCanvas.addEventListener('touchmove', (e) => {
    if (isUserDraggingPad) {
      handlePointer(e);
      e.preventDefault();
    }
  }, { passive: false });
  joyCanvas.addEventListener('touchend', (e) => {
    if (isUserDraggingPad) {
      isUserDraggingPad = false;
      curRud = 0;
      curThr = 0;
      document.getElementById('throttleSlider').value = 0;
      document.getElementById('rudderSlider').value = 0;
      updateSliders();
      sendActuators();
      e.preventDefault();
    }
  }, { passive: false });
}

// Inicializar Canvas
drawJoystickPad(0, 0);

setInterval(() => {
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      const a = data.actuators;
      if (!a) return;
      document.getElementById('curMotor').innerText = a.motor_status_str || 'idle';
      document.getElementById('curAnchor').innerText = a.anchor_status_str || 'recolhida';
      document.getElementById('curDepth').innerText = (a.anchor_depth_m || 0).toFixed(2) + ' m';
      document.getElementById('curRack').innerText = a.rack_released ? 'LIVRE' : 'TRAVADA';

      const hd = document.getElementById('hallDepthVal');
      if (hd && a.anchor_depth_m !== undefined) {
        hd.innerText = a.anchor_depth_m.toFixed(2) + ' m (' + (a.anchor_depth_cm || 0) + ' cm)';
      }
      const hr = document.getElementById('hallRevsVal');
      if (hr && a.anchor_revs !== undefined) {
        hr.innerText = a.anchor_revs.toFixed(2);
      }
      const hp = document.getElementById('hallPulsesVal');
      if (hp && a.anchor_pulses !== undefined) {
        hp.innerText = a.anchor_pulses;
      }
      const hc = document.getElementById('hallCircVal');
      if (hc && a.anchor_drum_diam_mm !== undefined) {
        const circ = (Math.PI * a.anchor_drum_diam_mm / 10.0);
        hc.innerText = circ.toFixed(1) + ' cm';
      }
      const lb = document.getElementById('anchorLimitBadge');
      if (lb) {
        if (a.anchor_limit) {
          lb.innerText = 'Fim de Curso: NO TOPO (Acionado)';
          lb.style.background = '#059669';
          lb.style.color = '#fff';
        } else {
          lb.innerText = 'Fim de Curso: LIVRE';
          lb.style.background = '#1e293b';
          lb.style.color = 'var(--muted)';
        }
      }

      if (!isUserDraggingThr && !isUserDraggingPad && a.throttle !== undefined) {
        document.getElementById('throttleSlider').value = a.throttle;
        document.getElementById('thrVal').innerText = a.throttle + '%';
      }

      if (!isUserDraggingRud && !isUserDraggingPad && a.rudder !== undefined) {
        document.getElementById('rudderSlider').value = a.rudder;
        document.getElementById('rudVal').innerText = a.rudder + '%';
      }

      if (!isUserDraggingPad && a.throttle !== undefined && a.rudder !== undefined) {
        drawJoystickPad(a.throttle, a.rudder);
        updateJoyBadge(a.throttle, a.rudder);
      }
    }).catch(() => {});
}, 250);
</script>
"""

# Config Page
CONFIG_CONTENT = """
<style>
  :root { interpolate-size: allow-keywords; }
  .fa-chevron-down:before { content: '\\f078'; }
  .fa-chevron-up:before { content: '\\f077'; }
  .fa-angles-down:before { content: '\\f103'; }
  .fa-angles-up:before { content: '\\f102'; }
  .cfg-collapse-toolbar {
    display: flex;
    align-items: center;
    justify-content: space-between;
    flex-wrap: wrap;
    gap: 10px;
    background: var(--card);
    border: 1px solid var(--card-border);
    border-radius: 12px;
    padding: 10px 16px;
    margin-bottom: 16px;
    box-shadow: var(--card-shadow);
  }
  .cfg-collapse-toolbar-info {
    display: flex;
    align-items: center;
    gap: 8px;
    font-size: 0.85rem;
    font-weight: 600;
    color: var(--muted);
  }
  .cfg-collapse-toolbar-actions {
    display: flex;
    align-items: center;
    gap: 8px;
    flex-wrap: wrap;
  }
  .collapsible-card > .card-title {
    display: flex !important;
    align-items: center !important;
    justify-content: space-between !important;
    flex-wrap: nowrap !important;
    gap: 12px !important;
    cursor: pointer;
    user-select: none;
    transition: margin-bottom 0.2s ease;
  }
  .collapsible-card > .card-title > :first-child {
    flex: 1 1 auto;
    min-width: 0;
    line-height: 1.35;
  }
  .collapsible-card.is-collapsed {
    padding-top: 14px;
    padding-bottom: 14px;
  }
  .collapsible-card.is-collapsed > .card-title {
    margin-bottom: 0 !important;
  }
  .card-title-right {
    display: inline-flex !important;
    align-items: center !important;
    justify-content: flex-end !important;
    gap: 8px !important;
    flex-wrap: nowrap !important;
    flex-shrink: 0 !important;
    margin-left: auto !important;
  }
  @media (max-width: 640px) {
    .card-title-right {
      flex-wrap: wrap !important;
    }
  }
  .card-collapse-btn {
    width: 30px;
    height: 30px;
    border-radius: 8px;
    border: 1px solid var(--card-border);
    background: var(--stat-box-bg);
    color: var(--muted);
    display: inline-flex;
    align-items: center;
    justify-content: center;
    cursor: pointer;
    padding: 0;
    flex-shrink: 0;
    margin-left: 2px;
    transition: background 0.2s ease, color 0.2s ease, border-color 0.2s ease;
  }
  .card-collapse-btn:hover,
  .collapsible-card > .card-title:hover .card-collapse-btn {
    border-color: var(--primary);
    color: var(--primary);
    background: rgba(6, 182, 212, 0.12);
  }
  .card-collapse-btn:focus-visible {
    outline: 2px solid var(--primary);
    outline-offset: 2px;
  }
  .card-collapse-icon {
    font-size: 0.82rem;
    transition: transform 0.25s ease;
    pointer-events: none;
  }
  .collapsible-card.is-collapsed .card-collapse-icon {
    transform: rotate(-90deg);
  }
  .collapsible-card-body {
    block-size: auto;
    overflow: hidden;
    transition: block-size 0.25s ease-out;
  }
  .collapsible-card.is-collapsed > .collapsible-card-body {
    block-size: 0;
  }
  .collapsible-card-inner {
    padding-top: 2px;
  }
  @media (prefers-reduced-motion: reduce) {
    .collapsible-card > .card-title,
    .card-collapse-btn,
    .card-collapse-icon,
    .collapsible-card-body {
      transition: none !important;
    }
  }
</style>
<div class="cfg-collapse-toolbar">
  <div class="cfg-collapse-toolbar-info">
    <i class="fa-solid fa-sliders" style="color:var(--primary);"></i>
    <span>Painéis de Configuração Colapsáveis (clique no cabeçalho de qualquer painel para recolher/expandir)</span>
  </div>
  <div class="cfg-collapse-toolbar-actions">
    <button type="button" class="btn btn-secondary" style="padding:6px 12px;font-size:0.78rem;" onclick="setAllConfigPanels(false)">
      <i class="fa-solid fa-angles-down"></i> Expandir Todos
    </button>
    <button type="button" class="btn btn-secondary" style="padding:6px 12px;font-size:0.78rem;" onclick="setAllConfigPanels(true)">
      <i class="fa-solid fa-angles-up"></i> Colapsar Todos
    </button>
  </div>
</div>

<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-gear"></i> Definições Gerais do Rover</span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
    As opções abaixo são gravadas sincronizadamente no ficheiro <code>/config.json</code> do Cartão MicroSD e na partição não-volátil NVS do ESP32.
  </p>

  <div class="grid-4">
    <div class="stat-box">
      <div class="stat-label">ID Ativo</div>
      <div class="stat-value" id="summaryId" style="color:var(--primary);">Rover-1</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Brilho do Ecrã</div>
      <div class="stat-value" id="summaryBright" style="color:var(--yellow);">80%</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">SSID AP Local</div>
      <div class="stat-value" id="summarySsid" style="font-size:0.95rem;word-break:break-all;">WindDragon-AP</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Estado do MicroSD</div>
      <div class="stat-value" id="summarySd" style="font-size:0.95rem;color:var(--green);">Cartão Pronto</div>
    </div>
  </div>
</div>

<form id="configForm" onsubmit="saveAllConfig(event)">
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-sun"></i> Brilho do Ecrã (Display LCD ST7789)</span>
      <span id="brightValBadge" class="badge" style="background:#1e293b;color:var(--primary);font-size:0.9rem;font-weight:700;">80%</span>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
      Ajuste o brilho da retroiluminação por PWM (LEDC GPIO 22). Ao mover o cursor, o ecrã atualiza em tempo real.
    </p>

    <div style="background:rgba(0,0,0,0.25);padding:18px;border-radius:12px;border:1px solid var(--card-border);">
      <div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:10px;">
        <span style="font-size:0.85rem;color:var(--muted);"><i class="fa-solid fa-moon"></i> 5% Mínimo</span>
        <span id="brightDisplayVal" style="font-size:1.8rem;font-weight:700;color:var(--primary);">80%</span>
        <span style="font-size:0.85rem;color:var(--muted);"><i class="fa-solid fa-sun"></i> 100% Máximo</span>
      </div>
      <input type="range" id="cfg_bright" min="5" max="100" step="1" value="80" class="slider" oninput="onBrightSlide(this.value)" onchange="onBrightChange(this.value)">

      <div style="display:flex;gap:8px;margin-top:16px;flex-wrap:wrap;">
        <button type="button" onclick="setPreset(25)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-moon"></i> 25% (Poupança)</button>
        <button type="button" onclick="setPreset(50)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-cloud-sun"></i> 50% (Normal)</button>
        <button type="button" onclick="setPreset(75)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-sun"></i> 75% (Dia)</button>
        <button type="button" onclick="setPreset(100)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-bolt"></i> 100% (Sol Máximo)</button>
      </div>
    </div>
  </div>

  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-robot"></i> Identificação do Rover & Rádio LoRa</span>
    </div>
    <div class="grid-2">
      <div class="form-group">
        <label class="stat-label">ID do Rover (1 - 254):</label>
        <input type="number" id="cfg_id" min="1" max="254" required value="1" oninput="updateIdPreview(this.value)">
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">
          Identificador único: <strong id="roverTag" style="color:var(--primary);">ROVER-01</strong>
        </small>
      </div>
      <div class="form-group">
        <label class="stat-label">Tipo de Equipamento:</label>
        <input type="text" disabled value="WindDragons Autonomous Surface Rover / Buoy" style="background:#0b1120;color:var(--muted);cursor:not-allowed;">
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">Hardware: ESP32-C6 + ST7789 1.47" + LoRa SX1278 + MicroSD</small>
      </div>
    </div>
    <div style="margin-top:16px;padding-top:16px;border-top:1px solid var(--card-border);display:flex;align-items:center;gap:16px;flex-wrap:wrap;">
      <div class="form-group" style="flex:1;min-width:240px;margin-bottom:0;">
        <label class="stat-label" for="cfg_mac"><i class="fa-solid fa-fingerprint"></i> Endereço MAC de Hardware (Wi-Fi / Portal WindDragons):</label>
        <div style="display:flex;gap:6px;margin-top:6px;">
          <input type="text" id="cfg_mac" readonly value="--:--:--:--:--:--" style="margin-top:0;font-family:monospace;font-size:1.05rem;font-weight:700;letter-spacing:0.06em;color:var(--primary);background:var(--stat-box-bg);cursor:text;">
          <button type="button" onclick="copyRoverMac()" class="btn btn-secondary" style="padding:0 14px;white-space:nowrap;font-size:0.85rem;" title="Copiar Endereço MAC">
            <i class="fa-regular fa-copy"></i> Copiar
          </button>
        </div>
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">
          Identificador único de hardware utilizado para associar este Rover na Base Station e no portal WindDragons.
        </small>
      </div>
      <div id="roverMacQrBox" style="text-align:center;flex-shrink:0;">
        <img id="roverMacQr" src="/api/mac/qr.svg" alt="QR Code MAC Address" width="96" height="96" style="border-radius:10px;display:block;margin:0 auto;" onerror="document.getElementById('roverMacQrBox').style.display='none';">
        <div style="font-size:0.7rem;color:var(--muted);margin-top:4px;"><i class="fa-solid fa-qrcode"></i> QR MAC</div>
      </div>
    </div>
  </div>

  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-tower-broadcast"></i> Ponto de Acesso Local (WiFi AP)</span>
    </div>
    <div class="grid-2">
      <div class="form-group">
        <label class="stat-label">Nome da Rede AP (SSID):</label>
        <input type="text" id="cfg_ssid" required value="WindDragon-AP">
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">Nome do WiFi emitido quando em modo AP</small>
      </div>
      <div class="form-group">
        <label class="stat-label">Palavra-passe do AP (mín. 8 caracteres):</label>
        <div style="display:flex;gap:6px;">
          <input type="password" id="cfg_pass" minlength="8" required value="12345678" style="margin-top:0;">
          <button type="button" onclick="togglePass()" class="btn btn-secondary" style="padding:0 12px;font-size:0.85rem;"><i id="passEye" class="fa-solid fa-eye"></i></button>
        </div>
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">Segurança WPA2-PSK para acesso local</small>
      </div>
    </div>
  </div>

  <div class="card" style="border:1px solid #f59e0b;">
    <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
      <span><i class="fa-solid fa-gamepad"></i> Joystick Analógico Físico Onboard (GPIO 3 / GPIO 0)</span>
      <span id="joyCfgBadge" class="badge" style="background:#065f46;color:#6ee7b7;font-size:0.82rem;">ATIVO (MONTADO)</span>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
      Ative ou desative a leitura do joystick analógico físico na placa do Rover. <strong>Desative esta opção nas situações em que o joystick não está fisicamente montado</strong> para evitar leituras flutuantes nos pinos ADC (GPIO 3 e GPIO 0) e acionamentos involuntários do motor ou leme.
    </p>
    <div style="display:flex;flex-wrap:wrap;gap:14px;align-items:center;justify-content:space-between;">
      <div style="display:flex;align-items:center;gap:12px;padding:12px 16px;background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:8px;flex:1;min-width:260px;">
        <input type="checkbox" id="cfg_joystick_enabled" checked onchange="saveJoystickConfig(this.checked)" style="width:20px;height:20px;margin:0;cursor:pointer;">
        <label for="cfg_joystick_enabled" style="cursor:pointer;font-size:0.95rem;font-weight:600;">
          Habilitar Joystick Analógico Físico no Rover
          <div style="font-size:0.75rem;font-weight:normal;color:var(--muted);margin-top:2px;">Desmarque quando o Rover operar sem joystick físico soldado/ligado na PCB.</div>
        </label>
      </div>
    </div>
  </div>

  <div class="card" style="border:1px solid #10b981;">
    <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
      <span><i class="fa-solid fa-sliders"></i> Calibração do Servo "Travão da Cremalheira" (GPIO 21)</span>
      <span id="rackDirBadge" class="badge" style="background:#065f46;color:#6ee7b7;font-size:0.82rem;">DIREÇÃO: INVERTIDA</span>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
      Configure a direção de atuação do servo, o <strong>sweet spot de encosto da cremalheira</strong> (travada) e o <strong>ponto onde fica livre</strong> (solta).
    </p>
    <div class="grid-2" style="margin-bottom:14px;">
      <div class="form-group">
        <label class="stat-label">Sweet Spot de Encosto / Travada (0° a 180°):</label>
        <div style="display:flex;gap:8px;align-items:center;margin-top:6px;">
          <input type="number" id="cfg_rack_engaged" min="0" max="180" required value="0" style="margin:0;">
          <button type="button" onclick="testRackPoint('engaged')" class="btn btn-secondary" style="padding:10px 14px;white-space:nowrap;" title="Mover servo para o ponto de encosto"><i class="fa-solid fa-play"></i> Testar</button>
        </div>
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">Posição onde o travão encosta/engata na cremalheira</small>
      </div>
      <div class="form-group">
        <label class="stat-label">Ponto Livre / Solta (0° a 180°):</label>
        <div style="display:flex;gap:8px;align-items:center;margin-top:6px;">
          <input type="number" id="cfg_rack_released" min="0" max="180" required value="90" style="margin:0;">
          <button type="button" onclick="testRackPoint('released')" class="btn btn-secondary" style="padding:10px 14px;white-space:nowrap;" title="Mover servo para o ponto livre"><i class="fa-solid fa-play"></i> Testar</button>
        </div>
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">Posição onde a cremalheira fica livre para largar âncora</small>
      </div>
    </div>

    <div style="display:flex;flex-wrap:wrap;gap:14px;align-items:center;justify-content:space-between;margin-bottom:14px;">
      <div style="display:flex;align-items:center;gap:10px;padding:10px 14px;background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:8px;">
        <input type="checkbox" id="cfg_rack_inverted" checked onchange="saveRackConfig()" style="width:18px;height:18px;margin:0;cursor:pointer;">
        <label for="cfg_rack_inverted" style="cursor:pointer;font-size:0.9rem;font-weight:600;">Inverter Direção do Servo da Cremalheira</label>
      </div>
      <button type="button" onclick="saveRackConfig()" class="btn btn-primary"><i class="fa-solid fa-floppy-disk"></i> Guardar Calibração Cremalheira</button>
    </div>

    <div style="background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:8px;padding:14px;">
      <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;flex-wrap:wrap;gap:6px;">
        <span class="stat-label"><i class="fa-solid fa-compass-drafting"></i> Teste / Pesquisa de Sweet Spot Ao Vivo (0° a 180°):</span>
        <span id="rackLiveAngleVal" style="font-size:1.1rem;font-weight:700;color:var(--primary);">0° (2000 µs)</span>
      </div>
      <input type="range" id="rackTestSlider" min="0" max="180" step="1" value="0" class="slider" oninput="isUserDraggingRack=true;onRackTestSlide(this.value)" onchange="isUserDraggingRack=false;onRackTestSlide(this.value)">
      <div class="btn-group" style="margin-top:10px;">
        <button type="button" onclick="stepRackTest(-5)" class="btn btn-secondary">-5°</button>
        <button type="button" onclick="stepRackTest(-1)" class="btn btn-secondary">-1°</button>
        <button type="button" onclick="stepRackTest(1)" class="btn btn-secondary">+1°</button>
        <button type="button" onclick="stepRackTest(5)" class="btn btn-secondary">+5°</button>
        <button type="button" onclick="useCurrentAsRack('engaged')" class="btn btn-secondary" style="background:#065f46;color:#fff;"><i class="fa-solid fa-lock"></i> Usar Atual como Encosto</button>
        <button type="button" onclick="useCurrentAsRack('released')" class="btn btn-secondary" style="background:#92400e;color:#fff;"><i class="fa-solid fa-lock-open"></i> Usar Atual como Livre</button>
        <button type="button" onclick="relaxRackServo()" class="btn btn-secondary" style="background:#475569;color:#fff;"><i class="fa-solid fa-feather"></i> Relaxar Servo</button>
      </div>
    </div>
  </div>

  <div class="card" style="border:1px solid #0284c7;">
    <div class="card-title">
      <span><i class="fa-solid fa-compass-drafting"></i> Calibração do Tambor do Guincho (Sensor Hall DRV5032 - GPIO 20)</span>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
      Defina o diâmetro físico do tambor do guincho e o número de ímanes por volta para cálculo exato dos metros de cabo desenrolado.
    </p>
    <div class="grid-2" style="margin-bottom:12px;">
      <div class="form-group">
        <label class="stat-label">Diâmetro do Tambor (mm):</label>
        <input type="number" id="cfg_drum_diam" step="0.5" min="5" max="500" required value="30.0" oninput="updateDrumPreview()">
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">Perímetro calculado: <strong id="cfg_drum_circ" style="color:var(--yellow);">9.4 cm / volta</strong></small>
      </div>
      <div class="form-group">
        <label class="stat-label">Pulsos por Volta (Ímanes no Tambor):</label>
        <input type="number" id="cfg_pulses_per_rev" min="1" max="24" required value="1">
        <small style="color:var(--muted);font-size:0.75rem;margin-top:4px;display:block;">Número de ímanes detetados pelo sensor Hall por cada rotação</small>
      </div>
    </div>
    <div class="btn-group">
      <button type="button" onclick="saveAnchorConfig()" class="btn btn-primary"><i class="fa-solid fa-floppy-disk"></i> Guardar Calibração do Tambor</button>
    </div>
  </div>

  <div class="card" style="border:1px solid #a855f7;">
    <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
      <span><i class="fa-solid fa-lightbulb" style="color:#c084fc;"></i> Teste e Configuração da Fita de LEDs WS2812B (GPIO 19 - Conector STRB)</span>
      <span id="ledModeBadge" class="badge" style="background:#3b0764;color:#e9d5ff;border:1px solid #9333ea;font-size:0.82rem;">MODO: OFF</span>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
      Teste interativamente as cores, animações e estroboscópio da fita de LEDs endereçáveis WS2812B ligada ao pino <strong>GPIO 19 (STRB)</strong> do Coprocessador C6.
    </p>

    <div style="margin-bottom:14px;">
      <div class="stat-label" style="margin-bottom:8px;"><i class="fa-solid fa-wand-magic-sparkles"></i> Modos de Animação e Sinalização Náutica:</div>
      <div class="btn-group">
        <button type="button" onclick="testLedMode('OFF')" class="btn btn-danger" style="background:#dc2626;"><i class="fa-solid fa-power-off"></i> Desligar (OFF)</button>
        <button type="button" onclick="testLedMode('STROBE')" class="btn btn-secondary" style="background:#0284c7;color:#fff;"><i class="fa-solid fa-bolt"></i> Strobe Náutico (Duplo Flash)</button>
        <button type="button" onclick="testLedMode('NAV')" class="btn btn-secondary" style="background:linear-gradient(90deg,#dc2626,#16a34a);color:#fff;">Bombordo / Estibordo (NAV)</button>
        <button type="button" onclick="testLedMode('BEACON')" class="btn btn-secondary" style="background:#d97706;color:#fff;">Farol Âmbar (Beacon)</button>
        <button type="button" onclick="testLedMode('RAINBOW')" class="btn btn-secondary" style="background:linear-gradient(90deg,#ef4444,#eab308,#22c55e,#3b82f6,#a855f7);color:#fff;">Arco-Íris (Rainbow)</button>
        <button type="button" onclick="testLedMode('CHASE')" class="btn btn-secondary" style="background:#0891b2;color:#fff;">Scanner Pixel-a-Pixel (Chase)</button>
        <button type="button" onclick="testLedMode('POLICE')" class="btn btn-secondary" style="background:linear-gradient(90deg,#dc2626,#2563eb);color:#fff;">Emergência (Vermelho/Azul)</button>
      </div>
    </div>

    <div style="margin-bottom:14px;background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:8px;padding:12px;">
      <div class="stat-label" style="margin-bottom:8px;"><i class="fa-solid fa-palette"></i> Teste de Cores Sólidas (Todos os LEDs):</div>
      <div style="display:flex;flex-wrap:wrap;gap:8px;align-items:center;">
        <button type="button" onclick="testLedColor(255,0,0,'VERMELHO')" class="btn" style="background:#ef4444;color:#fff;padding:8px 14px;">Vermelho</button>
        <button type="button" onclick="testLedColor(0,255,0,'VERDE')" class="btn" style="background:#22c55e;color:#0f172a;padding:8px 14px;">Verde</button>
        <button type="button" onclick="testLedColor(0,0,255,'AZUL')" class="btn" style="background:#3b82f6;color:#fff;padding:8px 14px;">Azul</button>
        <button type="button" onclick="testLedColor(255,255,255,'BRANCO')" class="btn" style="background:#f8fafc;color:#0f172a;padding:8px 14px;">Branco Puro</button>
        <button type="button" onclick="testLedColor(255,160,0,'ÂMBAR')" class="btn" style="background:#f59e0b;color:#0f172a;padding:8px 14px;">Âmbar</button>
        <button type="button" onclick="testLedColor(0,255,255,'CIANO')" class="btn" style="background:#06b6d4;color:#0f172a;padding:8px 14px;">Ciano</button>
        <button type="button" onclick="testLedColor(255,0,255,'MAGENTA')" class="btn" style="background:#d946ef;color:#fff;padding:8px 14px;">Magenta</button>
        <div style="display:flex;align-items:center;gap:6px;margin-left:auto;">
          <label style="font-size:0.8rem;color:var(--muted);">Cor Personalizada:</label>
          <input type="color" id="ledCustomColor" value="#00e5ff" onchange="testLedHex(this.value)" style="width:46px;height:36px;padding:2px;margin:0;cursor:pointer;background:#0f172a;border:1px solid #475569;border-radius:6px;">
        </div>
      </div>
    </div>

    <div style="display:flex;flex-wrap:wrap;gap:16px;align-items:flex-end;background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:8px;padding:12px;">
      <div style="flex:1;min-width:220px;">
        <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;">
          <span class="stat-label">Brilho da Fita de LEDs (0% - 100%):</span>
          <span id="ledBrightVal" style="font-weight:700;color:#c084fc;font-size:1.05rem;">100%</span>
        </div>
        <input type="range" id="cfg_led_bright" min="0" max="100" step="1" value="100" class="slider" oninput="onLedBrightSlide(this.value)">
      </div>
      <div>
        <label style="display:block;font-size:0.8rem;color:var(--muted);margin-bottom:4px;">Nº de LEDs na Fita (1 - 120):</label>
        <input type="number" id="cfg_led_count" min="1" max="120" value="8" style="width:110px;margin:0;">
      </div>
      <button type="button" onclick="saveLedConfig()" class="btn btn-primary" style="background:#9333ea;color:#fff;">
        <i class="fa-solid fa-floppy-disk"></i> Guardar Config LEDs
      </button>
    </div>

    <!-- Animação e Sinalização Náutica por Modo de Operação (0 a 6) — Seleção Simples ou Combinada -->
    <div style="margin-top:14px;background:rgba(15,23,42,0.65);border:1px solid #4c1d95;border-radius:10px;padding:14px;" id="roverModeLedAnimsSection">
      <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;margin-bottom:8px;">
        <div class="stat-label" style="color:#e9d5ff;font-size:0.86rem;">
          <i class="fa-solid fa-wand-magic-sparkles" style="color:#a855f7;"></i> Animação e Sinalização Náutica por Modo de Operação (0 a 6) — Seleção Simples ou Combinada:
        </div>
        <span class="badge" style="background:#3b0764;color:#e9d5ff;border:1px solid #7e22ce;">MULTI-SELEÇÃO POR MODO</span>
      </div>
      <p style="color:var(--muted);font-size:0.8rem;margin:0 0 12px 0;">
        Para cada modo de operação do Rover, selecione <strong>uma animação</strong>, <strong>OFF</strong>, ou <strong>combine várias animações</strong> (ex.: <em>Luzes NAV + Strobe</em> sobrepõe o duplo-flash branco sobre Bombordo/Estibordo; múltiplas animações base alternam ciclicamente). A Estação Base também pode configurar estes modos remotamente via LoRa.
      </p>
      <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(290px,1fr));gap:10px;" id="ledModeAnimsGrid"></div>
      <div style="display:flex;flex-wrap:wrap;gap:10px;margin-top:12px;">
        <button type="button" class="btn btn-primary" style="flex:1;min-width:210px;background:#7e22ce;color:#fff;" onclick="saveLedModeAnims()">
          <i class="fa-solid fa-floppy-disk"></i> Guardar Animações por Modo
        </button>
        <button type="button" class="btn btn-secondary" onclick="resetLedModeAnims()">
          <i class="fa-solid fa-rotate-left"></i> Repor Padrão Náutico
        </button>
      </div>
    </div>
  </div>

  <!-- Card: Controlo da Cor por Modo e Intensidade do LED RGB da C6 (GPIO 8) -->
  <div class="card" style="border:1px solid #10b981;" id="c6LedCard">
    <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
      <span><i class="fa-solid fa-palette" style="color:#10b981;"></i> LED RGB do Coprocessador C6 — Cor por Modo &amp; Intensidade (GPIO 8)</span>
      <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">
        <span id="c6LedActiveBadge" class="badge" style="background:rgba(16,185,129,0.18);color:#a7f3d0;border:1px solid #10b981;display:inline-flex;align-items:center;gap:6px;">
          <span id="c6LedActiveDot" style="width:10px;height:10px;border-radius:50%;display:inline-block;background:#06B6D4;box-shadow:0 0 8px #06B6D4;"></span>
          MODO ATUAL: <strong id="c6LedActiveModeTxt">IDLE</strong>
        </span>
        <span id="c6LedBrtBadge" class="badge" style="background:#064e3b;color:#6ee7b7;border:1px solid #059669;">INTENSIDADE: 80%</span>
      </div>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
      Configure a <strong>intensidade de brilho (0% a 100%)</strong> e a <strong>cor RGB associada a cada modo de operação</strong> no LED RGB endereçável onboard do Coprocessador ESP32-C6 (<strong>GPIO 8</strong>). Pode pré-visualizar qualquer cor em tempo real na placa C6 antes de guardar.
    </p>

    <!-- Controlo de Intensidade do LED da C6 -->
    <div style="margin-bottom:14px;background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:10px;padding:14px;">
      <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;flex-wrap:wrap;gap:8px;">
        <label for="cfg_c6_led_bright" class="stat-label" style="font-size:0.82rem;color:var(--text);">
          <i class="fa-solid fa-sun" style="color:#fbbf24;"></i> Intensidade do LED da C6 (0% Desligado — 100% Máximo):
        </label>
        <span id="c6LedBrightVal" style="font-size:1.25rem;font-weight:800;color:#10b981;">80%</span>
      </div>
      <input type="range" id="cfg_c6_led_bright" min="0" max="100" step="1" value="80" class="slider" oninput="onC6LedBrightSlide(this.value)" onchange="onC6LedBrightChange(this.value)">
      <div style="display:flex;gap:8px;flex-wrap:wrap;margin-top:10px;">
        <button type="button" class="btn btn-secondary" style="padding:6px 12px;font-size:0.78rem;" onclick="setC6LedBrightPreset(0)"><i class="fa-solid fa-power-off"></i> 0% (Off)</button>
        <button type="button" class="btn btn-secondary" style="padding:6px 12px;font-size:0.78rem;" onclick="setC6LedBrightPreset(25)">25% (Noturno)</button>
        <button type="button" class="btn btn-secondary" style="padding:6px 12px;font-size:0.78rem;" onclick="setC6LedBrightPreset(50)">50% (Médio)</button>
        <button type="button" class="btn btn-secondary" style="padding:6px 12px;font-size:0.78rem;" onclick="setC6LedBrightPreset(80)">80% (Padrão)</button>
        <button type="button" class="btn btn-secondary" style="padding:6px 12px;font-size:0.78rem;" onclick="setC6LedBrightPreset(100)"><i class="fa-solid fa-bolt"></i> 100% (Sol)</button>
      </div>
    </div>

    <!-- Grelha de Cores por Modo (0..6) -->
    <div style="margin-bottom:14px;">
      <div class="stat-label" style="margin-bottom:8px;"><i class="fa-solid fa-sliders"></i> Cor do LED da C6 para cada Modo de Operação:</div>
      <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:10px;">
        <!-- 0: IDLE -->
        <div id="c6ModeCard_0" style="background:rgba(15,23,42,0.65);border:1px solid #10b981;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;">
          <div style="min-width:0;flex:1;">
            <div style="font-weight:700;font-size:0.84rem;color:var(--text);display:flex;align-items:center;gap:6px;">
              <span id="c6ModeDot_0" style="width:10px;height:10px;border-radius:50%;display:inline-block;background:#06B6D4;box-shadow:0 0 6px #06B6D4;flex-shrink:0;"></span>
              <span>0 &bull; IDLE (Standby)</span>
            </div>
            <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Aguardando missão / motores parados</div>
          </div>
          <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">
            <input type="color" id="cfg_c6_mode_color_0" value="#06B6D4" onchange="onC6ModeColorPick(0, this.value)" style="width:40px;height:34px;padding:2px;margin:0;cursor:pointer;background:#0f172a;border:1px solid #475569;border-radius:6px;">
            <span id="c6ModeHexLbl_0" style="font-family:monospace;font-size:0.76rem;color:var(--muted);min-width:58px;">#06B6D4</span>
            <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" onclick="testC6ModeColor(0)" title="Pré-visualizar esta cor por 3s no LED da C6"><i class="fa-solid fa-eye"></i></button>
          </div>
        </div>
        <!-- 1: MANUAL -->
        <div id="c6ModeCard_1" style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;">
          <div style="min-width:0;flex:1;">
            <div style="font-weight:700;font-size:0.84rem;color:var(--text);display:flex;align-items:center;gap:6px;">
              <span id="c6ModeDot_1" style="width:10px;height:10px;border-radius:50%;display:inline-block;background:#10B981;box-shadow:0 0 6px #10B981;flex-shrink:0;"></span>
              <span>1 &bull; MANUAL (Comando)</span>
            </div>
            <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Controlo manual ativo (Web / LoRa / Joystick)</div>
          </div>
          <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">
            <input type="color" id="cfg_c6_mode_color_1" value="#10B981" onchange="onC6ModeColorPick(1, this.value)" style="width:40px;height:34px;padding:2px;margin:0;cursor:pointer;background:#0f172a;border:1px solid #475569;border-radius:6px;">
            <span id="c6ModeHexLbl_1" style="font-family:monospace;font-size:0.76rem;color:var(--muted);min-width:58px;">#10B981</span>
            <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" onclick="testC6ModeColor(1)" title="Pré-visualizar esta cor por 3s no LED da C6"><i class="fa-solid fa-eye"></i></button>
          </div>
        </div>
        <!-- 2: HOLD STATION -->
        <div id="c6ModeCard_2" style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;">
          <div style="min-width:0;flex:1;">
            <div style="font-weight:700;font-size:0.84rem;color:var(--text);display:flex;align-items:center;gap:6px;">
              <span id="c6ModeDot_2" style="width:10px;height:10px;border-radius:50%;display:inline-block;background:#A855F7;box-shadow:0 0 6px #A855F7;flex-shrink:0;"></span>
              <span>2 &bull; HOLD STATION (Manter)</span>
            </div>
            <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Manutenção autónoma de posição GPS</div>
          </div>
          <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">
            <input type="color" id="cfg_c6_mode_color_2" value="#A855F7" onchange="onC6ModeColorPick(2, this.value)" style="width:40px;height:34px;padding:2px;margin:0;cursor:pointer;background:#0f172a;border:1px solid #475569;border-radius:6px;">
            <span id="c6ModeHexLbl_2" style="font-family:monospace;font-size:0.76rem;color:var(--muted);min-width:58px;">#A855F7</span>
            <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" onclick="testC6ModeColor(2)" title="Pré-visualizar esta cor por 3s no LED da C6"><i class="fa-solid fa-eye"></i></button>
          </div>
        </div>
        <!-- 3: ANCHORED -->
        <div id="c6ModeCard_3" style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;">
          <div style="min-width:0;flex:1;">
            <div style="font-weight:700;font-size:0.84rem;color:var(--text);display:flex;align-items:center;gap:6px;">
              <span id="c6ModeDot_3" style="width:10px;height:10px;border-radius:50%;display:inline-block;background:#F59E0B;box-shadow:0 0 6px #F59E0B;flex-shrink:0;"></span>
              <span>3 &bull; ANCHORED (Ancorado)</span>
            </div>
            <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Âncora lançada no fundo</div>
          </div>
          <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">
            <input type="color" id="cfg_c6_mode_color_3" value="#F59E0B" onchange="onC6ModeColorPick(3, this.value)" style="width:40px;height:34px;padding:2px;margin:0;cursor:pointer;background:#0f172a;border:1px solid #475569;border-radius:6px;">
            <span id="c6ModeHexLbl_3" style="font-family:monospace;font-size:0.76rem;color:var(--muted);min-width:58px;">#F59E0B</span>
            <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" onclick="testC6ModeColor(3)" title="Pré-visualizar esta cor por 3s no LED da C6"><i class="fa-solid fa-eye"></i></button>
          </div>
        </div>
        <!-- 4: GOTO TARGET -->
        <div id="c6ModeCard_4" style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;">
          <div style="min-width:0;flex:1;">
            <div style="font-weight:700;font-size:0.84rem;color:var(--text);display:flex;align-items:center;gap:6px;">
              <span id="c6ModeDot_4" style="width:10px;height:10px;border-radius:50%;display:inline-block;background:#3B82F6;box-shadow:0 0 6px #3B82F6;flex-shrink:0;"></span>
              <span>4 &bull; GOTO TARGET (Navegar)</span>
            </div>
            <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Navegação autónoma para Waypoint</div>
          </div>
          <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">
            <input type="color" id="cfg_c6_mode_color_4" value="#3B82F6" onchange="onC6ModeColorPick(4, this.value)" style="width:40px;height:34px;padding:2px;margin:0;cursor:pointer;background:#0f172a;border:1px solid #475569;border-radius:6px;">
            <span id="c6ModeHexLbl_4" style="font-family:monospace;font-size:0.76rem;color:var(--muted);min-width:58px;">#3B82F6</span>
            <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" onclick="testC6ModeColor(4)" title="Pré-visualizar esta cor por 3s no LED da C6"><i class="fa-solid fa-eye"></i></button>
          </div>
        </div>
        <!-- 5: RTL -->
        <div id="c6ModeCard_5" style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;">
          <div style="min-width:0;flex:1;">
            <div style="font-weight:700;font-size:0.84rem;color:var(--text);display:flex;align-items:center;gap:6px;">
              <span id="c6ModeDot_5" style="width:10px;height:10px;border-radius:50%;display:inline-block;background:#EC4899;box-shadow:0 0 6px #EC4899;flex-shrink:0;"></span>
              <span>5 &bull; RTL (Regresso Home)</span>
            </div>
            <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Retorno automático ao ponto de partida</div>
          </div>
          <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">
            <input type="color" id="cfg_c6_mode_color_5" value="#EC4899" onchange="onC6ModeColorPick(5, this.value)" style="width:40px;height:34px;padding:2px;margin:0;cursor:pointer;background:#0f172a;border:1px solid #475569;border-radius:6px;">
            <span id="c6ModeHexLbl_5" style="font-family:monospace;font-size:0.76rem;color:var(--muted);min-width:58px;">#EC4899</span>
            <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" onclick="testC6ModeColor(5)" title="Pré-visualizar esta cor por 3s no LED da C6"><i class="fa-solid fa-eye"></i></button>
          </div>
        </div>
        <!-- 6: FAILSAFE -->
        <div id="c6ModeCard_6" style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;">
          <div style="min-width:0;flex:1;">
            <div style="font-weight:700;font-size:0.84rem;color:var(--text);display:flex;align-items:center;gap:6px;">
              <span id="c6ModeDot_6" style="width:10px;height:10px;border-radius:50%;display:inline-block;background:#EF4444;box-shadow:0 0 6px #EF4444;flex-shrink:0;"></span>
              <span>6 &bull; FAILSAFE (Emergência 2Hz)</span>
            </div>
            <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Perda de sinal / paragem de segurança (pisca a 2 Hz)</div>
          </div>
          <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">
            <input type="color" id="cfg_c6_mode_color_6" value="#EF4444" onchange="onC6ModeColorPick(6, this.value)" style="width:40px;height:34px;padding:2px;margin:0;cursor:pointer;background:#0f172a;border:1px solid #475569;border-radius:6px;">
            <span id="c6ModeHexLbl_6" style="font-family:monospace;font-size:0.76rem;color:var(--muted);min-width:58px;">#EF4444</span>
            <button type="button" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" onclick="testC6ModeColor(6)" title="Pré-visualizar esta cor por 3s no LED da C6"><i class="fa-solid fa-eye"></i></button>
          </div>
        </div>
      </div>
    </div>

    <!-- Botões de Ação do Card C6 LED -->
    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:10px;padding:12px;">
      <div class="btn-group">
        <button type="button" onclick="saveC6LedConfig()" class="btn btn-primary" style="background:#10b981;color:#0f172a;">
          <i class="fa-solid fa-floppy-disk"></i> Guardar Config LED da C6
        </button>
        <button type="button" onclick="resetC6LedDefaults()" class="btn btn-secondary">
          <i class="fa-solid fa-rotate"></i> Repor Cores Padrão
        </button>
      </div>
      <span style="font-size:0.78rem;color:var(--muted);">
        <i class="fa-solid fa-microchip"></i> Sincronizado em tempo real via UART com o ESP32-C6 (GPIO 8)
      </span>
    </div>
  </div>

  <div class="card" style="border:1px solid #06b6d4;" id="compassDebugCard">
    <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
      <span><i class="fa-solid fa-compass" style="color:var(--primary);"></i> Bússola Magnética &amp; IMU 9-DOF GY-BNO055 (J_EXP: IO1=SDA, IO11=SCL)</span>
      <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
        <span id="cfgCmpI2cBadge" class="badge" style="background:#1e293b;color:#38bdf8;border:1px solid #0284c7;font-family:monospace;">I2C: 0x28</span>
        <span id="cfgCmpStatusBadge" class="badge" style="background:#78350f;color:#fde68a;border:1px solid #b45309;">A DETETAR BNO055...</span>
      </div>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
      Depuração em tempo real, estado de calibração dos 4 subsistemas internos Bosch (Sistema, Giroscópio, Acelerómetro e Magnetómetro) e alinhamento de proa da bússola ligada em <strong>J_EXP (3V3, GND, SCL=IO11, SDA=IO1)</strong>.
    </p>

    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:16px;margin-bottom:14px;">
      <!-- Rosa dos Ventos Visual + Rumo Ao Vivo -->
      <div style="background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:10px;padding:14px;display:flex;align-items:center;justify-content:space-around;gap:14px;">
        <div style="position:relative;width:110px;height:110px;border-radius:50%;border:2px solid #0284c7;background:#090d16;display:flex;align-items:center;justify-content:center;box-shadow:inset 0 0 15px rgba(6,182,212,0.2);flex-shrink:0;">
          <span style="position:absolute;top:4px;font-size:0.7rem;font-weight:800;color:#ef4444;">N</span>
          <span style="position:absolute;bottom:4px;font-size:0.65rem;font-weight:700;color:#64748b;">S</span>
          <span style="position:absolute;right:6px;font-size:0.65rem;font-weight:700;color:#64748b;">E</span>
          <span style="position:absolute;left:6px;font-size:0.65rem;font-weight:700;color:#64748b;">O</span>
          <div id="cfgCmpNeedle" style="width:100%;height:100%;position:absolute;top:0;left:0;transition:transform 0.25s ease-out;transform:rotate(0deg);">
            <div style="width:0;height:0;border-left:6px solid transparent;border-right:6px solid transparent;border-bottom:36px solid #ef4444;margin:16px auto 0;"></div>
            <div style="width:0;height:0;border-left:6px solid transparent;border-right:6px solid transparent;border-top:36px solid #38bdf8;margin:0 auto;"></div>
          </div>
          <div style="width:10px;height:10px;border-radius:50%;background:#f8fafc;z-index:2;border:2px solid #090d16;"></div>
        </div>
        <div style="flex:1;">
          <div class="stat-label">Rumo Proa (Calibrado)</div>
          <div style="display:flex;align-items:baseline;gap:8px;">
            <span id="cfgCmpHeading" style="font-size:1.85rem;font-weight:800;color:var(--primary);">0.0°</span>
            <span id="cfgCmpCardDir" style="font-size:0.95rem;font-weight:700;color:var(--yellow);">N</span>
          </div>
          <div style="font-size:0.78rem;color:var(--muted);margin-top:4px;">
            Bruto Sensor: <strong id="cfgCmpRaw" style="color:var(--text);">0.0°</strong> &bull; Offset: <strong id="cfgCmpOffVal" style="color:var(--green);">0.0°</strong>
          </div>
          <div style="font-size:0.78rem;color:var(--muted);margin-top:2px;">
            Fonte Ativa: <strong id="cfgCmpSource" style="color:#38bdf8;">--</strong>
          </div>
        </div>
      </div>

      <!-- Inclinómetro Todo-Terreno 3D (Esferas Roll & Pitch) + Níveis de Calibração NDOF -->
      <div style="background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:10px;padding:14px;display:flex;flex-direction:column;justify-content:space-between;gap:12px;">
        <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;">
          <!-- Esfera Roll (Adornamento Lateral) -->
          <div style="background:#090d16;border:1px solid #1e293b;border-radius:10px;padding:10px;display:flex;flex-direction:column;align-items:center;gap:6px;">
            <div class="stat-label" style="font-size:0.7rem;letter-spacing:0.04em;">ROLL (LATERAL)</div>
            <div style="position:relative;width:92px;height:92px;border-radius:50%;border:2px solid #0284c7;background:#090d16;overflow:hidden;box-shadow:inset 0 0 14px rgba(0,0,0,0.9),0 0 10px rgba(56,189,248,0.15);display:flex;align-items:center;justify-content:center;">
              <div id="cfgRollSphere" style="position:absolute;width:130%;height:130%;transition:transform 0.25s ease-out;transform:rotate(0deg);display:flex;align-items:center;justify-content:center;">
                <div style="position:absolute;inset:0;background:linear-gradient(180deg,rgba(2,132,199,0.35) 0%,rgba(56,189,248,0.15) 50%,rgba(180,83,9,0.35) 50%,rgba(120,53,15,0.55) 100%);"></div>
                <div style="position:absolute;left:0;right:0;top:50%;height:2px;background:#38bdf8;box-shadow:0 0 6px #38bdf8;"></div>
                <svg viewBox="0 0 64 64" style="width:54px;height:54px;position:relative;z-index:2;filter:drop-shadow(0 2px 3px rgba(0,0,0,0.8));">
                  <path d="M14 36 L50 36 L44 44 L20 44 Z" fill="#38bdf8" stroke="#f8fafc" stroke-width="1.5"/>
                  <rect x="24" y="26" width="16" height="10" rx="2" fill="#0284c7" stroke="#f8fafc" stroke-width="1.2"/>
                  <line x1="32" y1="16" x2="32" y2="26" stroke="#facc15" stroke-width="2" stroke-linecap="round"/>
                  <circle cx="32" cy="15" r="2.5" fill="#ef4444"/>
                </svg>
              </div>
              <div style="position:absolute;inset:4px;border-radius:50%;border:1px dashed rgba(148,163,184,0.3);pointer-events:none;z-index:3;"></div>
              <div style="position:absolute;left:6px;right:6px;top:50%;border-top:1px dotted rgba(248,250,252,0.35);pointer-events:none;z-index:3;"></div>
              <span style="position:absolute;top:3px;font-size:0.55rem;font-weight:700;color:#94a3b8;z-index:3;">0°</span>
              <span style="position:absolute;left:4px;top:22px;font-size:0.5rem;color:#64748b;z-index:3;">-30°</span>
              <span style="position:absolute;right:4px;top:22px;font-size:0.5rem;color:#64748b;z-index:3;">+30°</span>
              <div style="position:absolute;inset:0;border-radius:50%;background:radial-gradient(circle at 30% 25%,rgba(255,255,255,0.16) 0%,rgba(255,255,255,0) 55%);pointer-events:none;z-index:4;"></div>
            </div>
            <div class="stat-value" id="cfgCmpRoll" style="font-size:1.15rem;color:#38bdf8;font-weight:800;">0.0°</div>
          </div>

          <!-- Esfera Pitch (Arfagem Longitudinal) -->
          <div style="background:#090d16;border:1px solid #1e293b;border-radius:10px;padding:10px;display:flex;flex-direction:column;align-items:center;gap:6px;">
            <div class="stat-label" style="font-size:0.7rem;letter-spacing:0.04em;">PITCH (LONGIT.)</div>
            <div style="position:relative;width:92px;height:92px;border-radius:50%;border:2px solid #8b5cf6;background:#090d16;overflow:hidden;box-shadow:inset 0 0 14px rgba(0,0,0,0.9),0 0 10px rgba(167,139,250,0.15);display:flex;align-items:center;justify-content:center;">
              <div id="cfgPitchSphere" style="position:absolute;width:130%;height:130%;transition:transform 0.25s ease-out;transform:rotate(0deg);display:flex;align-items:center;justify-content:center;">
                <div style="position:absolute;inset:0;background:linear-gradient(180deg,rgba(109,40,217,0.32) 0%,rgba(167,139,250,0.14) 50%,rgba(180,83,9,0.35) 50%,rgba(120,53,15,0.55) 100%);"></div>
                <div style="position:absolute;left:0;right:0;top:50%;height:2px;background:#a78bfa;box-shadow:0 0 6px #a78bfa;"></div>
                <svg viewBox="0 0 64 64" style="width:54px;height:54px;position:relative;z-index:2;filter:drop-shadow(0 2px 3px rgba(0,0,0,0.8));">
                  <path d="M10 35 L54 33 L46 43 L14 43 Z" fill="#a78bfa" stroke="#f8fafc" stroke-width="1.5"/>
                  <polygon points="24,34 38,34 35,25 26,25" fill="#7c3aed" stroke="#f8fafc" stroke-width="1.2"/>
                  <line x1="33" y1="17" x2="33" y2="25" stroke="#facc15" stroke-width="2" stroke-linecap="round"/>
                </svg>
              </div>
              <div style="position:absolute;inset:4px;border-radius:50%;border:1px dashed rgba(148,163,184,0.3);pointer-events:none;z-index:3;"></div>
              <div style="position:absolute;left:6px;right:6px;top:50%;border-top:1px dotted rgba(248,250,252,0.35);pointer-events:none;z-index:3;"></div>
              <span style="position:absolute;top:3px;font-size:0.55rem;font-weight:700;color:#94a3b8;z-index:3;">0°</span>
              <span style="position:absolute;left:4px;top:22px;font-size:0.5rem;color:#64748b;z-index:3;">-30°</span>
              <span style="position:absolute;right:4px;top:22px;font-size:0.5rem;color:#64748b;z-index:3;">+30°</span>
              <div style="position:absolute;inset:0;border-radius:50%;background:radial-gradient(circle at 30% 25%,rgba(255,255,255,0.16) 0%,rgba(255,255,255,0) 55%);pointer-events:none;z-index:4;"></div>
            </div>
            <div class="stat-value" id="cfgCmpPitch" style="font-size:1.15rem;color:#a78bfa;font-weight:800;">0.0°</div>
          </div>
        </div>
        <div>
          <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;">
            <span class="stat-label">Estado de Calibração NDOF (0 a 3):</span>
            <span id="cfgCmpCalHint" style="font-size:0.72rem;color:var(--yellow);">Mova em "8" para calibrar Mag</span>
          </div>
          <div style="display:grid;grid-template-columns:repeat(4,1fr);gap:6px;text-align:center;">
            <div style="background:#090d16;padding:6px 4px;border-radius:6px;border:1px solid #1e293b;">
              <div style="font-size:0.68rem;color:var(--muted);">SYS</div>
              <div id="cfgCalSys" style="font-weight:700;font-size:0.95rem;">0/3</div>
            </div>
            <div style="background:#090d16;padding:6px 4px;border-radius:6px;border:1px solid #1e293b;">
              <div style="font-size:0.68rem;color:var(--muted);">GYRO</div>
              <div id="cfgCalGyro" style="font-weight:700;font-size:0.95rem;">0/3</div>
            </div>
            <div style="background:#090d16;padding:6px 4px;border-radius:6px;border:1px solid #1e293b;">
              <div style="font-size:0.68rem;color:var(--muted);">ACCEL</div>
              <div id="cfgCalAccel" style="font-weight:700;font-size:0.95rem;">0/3</div>
            </div>
            <div style="background:#090d16;padding:6px 4px;border-radius:6px;border:1px solid #1e293b;">
              <div style="font-size:0.68rem;color:var(--muted);">MAG</div>
              <div id="cfgCalMag" style="font-weight:700;font-size:0.95rem;">0/3</div>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- Ações de Calibração de Proa, Offset e Diagnóstico -->
    <div style="background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:10px;padding:12px;display:flex;flex-wrap:wrap;gap:12px;align-items:flex-end;justify-content:space-between;">
      <div class="btn-group">
        <button type="button" onclick="cfgZeroCompass()" class="btn btn-primary">
          <i class="fa-solid fa-compass-drafting"></i> Alinhar Proa Atual = 0.0° (Norte)
        </button>
        <button type="button" onclick="cfgResetCompassOffset()" class="btn btn-secondary">
          <i class="fa-solid fa-rotate-left"></i> Repor Offset (0.0°)
        </button>
        <button type="button" onclick="cfgReinitCompass()" class="btn btn-secondary" style="background:#0284c7;color:#fff;">
          <i class="fa-solid fa-rotate"></i> Re-Scan I2C / Reiniciar BNO055
        </button>
        <button type="button" onclick="cfgDiagCompass()" class="btn btn-secondary">
          <i class="fa-solid fa-terminal"></i> Dump na Consola
        </button>
      </div>
      <div style="display:flex;align-items:flex-end;gap:8px;">
        <div>
          <label style="display:block;font-size:0.75rem;color:var(--muted);margin-bottom:4px;">Offset Manual (-180° a +180°):</label>
          <input type="number" id="cfg_cmp_offset" step="0.5" min="-180" max="180" value="0.0" style="width:110px;margin:0;">
        </div>
        <button type="button" onclick="cfgSaveCompassOffset()" class="btn btn-secondary" style="background:#065f46;color:#fff;">
          <i class="fa-solid fa-check"></i> Aplicar Offset
        </button>
      </div>
    </div>
  </div>

  <div class="card" style="border-color:var(--primary);">
    <div class="card-title">
      <span><i class="fa-solid fa-floppy-disk"></i> Gravar e Sincronizar Tudo</span>
    </div>
    <div id="statusMsg" style="display:none;padding:12px;border-radius:8px;margin-bottom:14px;font-size:0.9rem;"></div>
    <div class="btn-group">
      <button type="submit" class="btn btn-primary" style="padding:12px 24px;font-size:1rem;">
        <i class="fa-solid fa-floppy-disk"></i> Guardar no Ficheiro (/config.json + NVS)
      </button>
      <button type="button" onclick="loadConfig()" class="btn btn-secondary">
        <i class="fa-solid fa-rotate"></i> Recarregar do Ficheiro
      </button>
      <a href="/sd" class="btn btn-secondary">
        <i class="fa-solid fa-folder-open"></i> Explorar Ficheiros MicroSD
      </a>
    </div>
  </div>
</form>

<!-- Secção OTA (Dual ESP32-C6) -->
<div class="card" style="border-color:var(--primary);margin-top:24px;">
  <div class="card-title">
    <span><i class="fa-solid fa-cloud-arrow-up"></i> Atualização de Firmware Over-The-Air (OTA)</span>
    <span class="badge" style="background:#1e293b;color:var(--primary);font-size:0.85rem;font-weight:700;">Dual ESP32-C6</span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Envie um único pacote <code>rover_firmware.zip</code> contendo os binários de ambos os processadores (ou um ficheiro <code>.bin</code> individual).
    A atualização é sequencial e à prova de falhas: o <strong>Coprocessador C6</strong> é atualizado e validado primeiro, seguido pelo <strong>Master Lafvin</strong>.
  </p>

  <!-- Informações de Versão Ativa dos Módulos -->
  <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-bottom:16px;">
    <div style="background:rgba(15,23,42,0.7);padding:14px;border-radius:8px;border:1px solid var(--card-border);">
      <div style="color:var(--muted);font-size:0.75rem;text-transform:uppercase;font-weight:600;margin-bottom:4px;">
        <i class="fa-solid fa-microchip" style="color:var(--primary);margin-right:6px;"></i>Master Lafvin (LCD+SD+WiFi)
      </div>
      <div id="fwLafvinVer" style="font-size:1.3rem;font-weight:700;color:var(--green);">v2.1.0</div>
      <div style="color:var(--muted);font-size:0.7rem;margin-top:2px;">ST7789 Display & Servidor Web</div>
    </div>
    <div style="background:rgba(15,23,42,0.7);padding:14px;border-radius:8px;border:1px solid var(--card-border);">
      <div style="color:var(--muted);font-size:0.75rem;text-transform:uppercase;font-weight:600;margin-bottom:4px;">
        <i class="fa-solid fa-satellite-dish" style="color:var(--yellow);margin-right:6px;"></i>Coprocessador C6 (LoRa+Nav)
      </div>
      <div id="fwC6Ver" style="font-size:1.3rem;font-weight:700;color:var(--yellow);">A detetar...</div>
      <div style="color:var(--muted);font-size:0.7rem;margin-top:2px;">LoRa SX1278, GPS, ADC & Atuadores</div>
    </div>
  </div>

  <div id="otaDropZone" style="background:rgba(0,0,0,0.25);padding:24px;border-radius:12px;border:2px dashed var(--card-border);text-align:center;transition:all 0.3s;"
       ondragover="event.preventDefault();this.style.borderColor='var(--primary)';"
       ondragleave="this.style.borderColor='var(--card-border)';"
       ondrop="event.preventDefault();this.style.borderColor='var(--card-border)';if(event.dataTransfer.files.length)onOtaFileSelected(event.dataTransfer.files[0]);">
    <i class="fa-solid fa-file-zipper" style="font-size:2.8rem;color:var(--primary);margin-bottom:12px;display:inline-block;"></i>
    <div style="font-size:1.05rem;font-weight:600;margin-bottom:6px;">Arraste o pacote <code>rover_firmware.zip</code> para aqui</div>
    <div style="font-size:0.85rem;color:var(--muted);margin-bottom:16px;">O Master Waveshare gere autonomamente a extração no MicroSD, validação SHA-256, gravação do C6 e atualização final (.zip, c6.bin ou lafvin.bin)</div>
    <input type="file" id="otaFileInput" accept=".zip,.bin" style="display:none;" onchange="if(this.files.length)onOtaFileSelected(this.files[0])">
    <button type="button" class="btn btn-secondary" onclick="document.getElementById('otaFileInput').click()" style="padding:10px 20px;">
      <i class="fa-solid fa-folder-open"></i> Escolher Ficheiro de Firmware
    </button>
  </div>

  <!-- Painel de Progresso do OTA -->
  <div id="otaProgressPanel" style="display:none;margin-top:20px;background:#0b1120;padding:18px;border-radius:10px;border:1px solid var(--card-border);">
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;">
      <span id="otaStepTitle" style="font-weight:700;color:var(--primary);font-size:0.95rem;">
        <i class="fa-solid fa-spinner fa-spin"></i> A preparar atualização...
      </span>
      <span id="otaPercentText" style="font-weight:700;font-size:1rem;color:var(--text);">0%</span>
    </div>
    <div style="background:#1e293b;border-radius:6px;height:12px;overflow:hidden;margin-bottom:12px;">
      <div id="otaProgressBar" style="width:0%;height:100%;background:linear-gradient(90deg, #06b6d4, #10b981);transition:width 0.3s ease;"></div>
    </div>
    <div id="otaLogConsole" style="background:#030712;padding:12px;border-radius:6px;font-family:monospace;font-size:0.75rem;max-height:180px;overflow-y:auto;color:#94a3b8;line-height:1.5;">
      <div>[OTA] À espera de comando...</div>
    </div>
    <div style="margin-top:12px;display:flex;justify-content:flex-end;">
      <button type="button" id="btnCancelOta" class="btn btn-danger" onclick="cancelRoverOta()" style="padding:7px 14px;font-size:0.8rem;">
        <i class="fa-solid fa-xmark"></i> Cancelar OTA e Restaurar Ecrã
      </button>
    </div>
  </div>

  <!-- Firmwares Guardados no MicroSD (por versão) -->
  <div id="otaSdVersionsBox" style="margin-top:20px;background:rgba(15,23,42,0.55);padding:16px;border-radius:10px;border:1px solid var(--card-border);">
    <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;margin-bottom:6px;">
      <div style="font-weight:700;font-size:0.95rem;color:var(--text);">
        <i class="fa-solid fa-sd-card" style="color:var(--primary);margin-right:6px;"></i> Firmwares Guardados no MicroSD (por versão)
      </div>
      <button type="button" class="btn btn-secondary" onclick="loadOtaSdVersions()" style="padding:6px 12px;font-size:0.78rem;">
        <i class="fa-solid fa-rotate"></i> Atualizar
      </button>
    </div>
    <p style="color:var(--muted);font-size:0.8rem;margin-bottom:12px;">
      Permite reaplicar ou tentar novamente a gravação do <strong>C6</strong> ou do <strong>Master Lafvin</strong> diretamente a partir dos binários já extraídos no MicroSD, sem voltar a transferir o pacote ZIP.
    </p>
    <div id="otaSdVersionsList" style="display:flex;flex-direction:column;gap:10px;font-size:0.84rem;color:var(--muted);">
      <div>A carregar versões do MicroSD...</div>
    </div>
  </div>
</div>

<script>
let slideTimer = null;
let isUserDraggingRack = false;
let rackSlideTimer = null;

function onBrightSlide(v) {
  const dVal = document.getElementById('brightDisplayVal');
  if (dVal) dVal.innerText = v + '%';
  const bVal = document.getElementById('brightValBadge');
  if (bVal) bVal.innerText = v + '%';
  const sVal = document.getElementById('summaryBright');
  if (sVal) sVal.innerText = v + '%';
  if (slideTimer) clearTimeout(slideTimer);
  slideTimer = setTimeout(() => {
    fetch('/api/display/brightness?val=' + v, { method: 'POST' }).catch(() => {});
  }, 60);
}
function onBrightChange(v) {
  fetch('/api/display/brightness?val=' + v, { method: 'POST' }).catch(() => {});
}
function setPreset(v) {
  const bInp = document.getElementById('cfg_bright');
  if (bInp) bInp.value = v;
  onBrightSlide(v);
  onBrightChange(v);
}
function updateIdPreview(id) {
  const num = parseInt(id) || 1;
  const tag = 'ROVER-' + (num < 10 ? '0' : '') + num;
  const el = document.getElementById('roverTag');
  if (el) el.innerText = tag;
}
function togglePass() {
  const p = document.getElementById('cfg_pass');
  const eye = document.getElementById('passEye');
  const isPass = (p.type === 'password');
  p.type = isPass ? 'text' : 'password';
  if (eye) eye.className = isPass ? 'fa-solid fa-eye-slash' : 'fa-solid fa-eye';
}
function showStatus(msg, isErr = false) {
  const d = document.getElementById('statusMsg');
  if (!d) return;
  const parentCard = d.closest('.collapsible-card');
  if (parentCard && parentCard.classList.contains('is-collapsed') && typeof setCardCollapsed === 'function') {
    setCardCollapsed(parentCard, false, true);
  }
  d.style.display = 'block';
  d.style.background = isErr ? '#450a0a' : '#064e3b';
  d.style.color = isErr ? '#fecaca' : '#a7f3d0';
  d.innerHTML = (isErr ? '<i class="fa-solid fa-triangle-exclamation"></i> ' : '<i class="fa-solid fa-circle-check"></i> ') + msg;
  setTimeout(() => { d.style.display = 'none'; }, 4000);
}

function fallbackCopyInput(inputEl, onSuccess) {
  try {
    inputEl.focus();
    inputEl.select();
    inputEl.setSelectionRange(0, 99999);
    if (document.execCommand('copy')) { onSuccess(); return; }
  } catch (e) {}
  showStatus('Selecione e copie o MAC manualmente: ' + inputEl.value, true);
}
function copyRoverMac() {
  const el = document.getElementById('cfg_mac');
  const val = el ? el.value.trim() : '';
  if (!val || val.startsWith('--')) {
    showStatus('Endereço MAC ainda não disponível.', true);
    return;
  }
  const onCopied = () => {
    if (typeof showToast === 'function') showToast('MAC Address copiado: ' + val);
    showStatus('MAC Address copiado: ' + val);
  };
  if (navigator.clipboard && window.isSecureContext) {
    navigator.clipboard.writeText(val).then(onCopied).catch(() => fallbackCopyInput(el, onCopied));
  } else {
    fallbackCopyInput(el, onCopied);
  }
}

function updateRackBadge(inv) {
  const b = document.getElementById('rackDirBadge');
  if (!b) return;
  b.innerText = inv ? 'DIREÇÃO: INVERTIDA' : 'DIREÇÃO: NORMAL';
  b.style.background = inv ? '#065f46' : '#1e293b';
  b.style.color = inv ? '#6ee7b7' : 'var(--muted)';
}

function onRackTestSlide(val) {
  const ang = Math.max(0, Math.min(180, parseInt(val) || 0));
  const inv = document.getElementById('cfg_rack_inverted')?.checked ?? true;
  const eff = inv ? (180 - ang) : ang;
  const us = Math.round(1000 + (eff / 180.0) * 1000);
  const lbl = document.getElementById('rackLiveAngleVal');
  if (lbl) lbl.innerText = ang + '° (' + us + ' µs)';
  if (rackSlideTimer) clearTimeout(rackSlideTimer);
  rackSlideTimer = setTimeout(() => {
    fetch('/api/control/rack/config', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ test_angle: ang })
    }).catch(() => {});
  }, 40);
}

function stepRackTest(delta) {
  const s = document.getElementById('rackTestSlider');
  if (!s) return;
  let v = Math.max(0, Math.min(180, (parseInt(s.value) || 0) + delta));
  s.value = v;
  onRackTestSlide(v);
}

function testRackPoint(which) {
  const id = which === 'engaged' ? 'cfg_rack_engaged' : 'cfg_rack_released';
  const v = Math.max(0, Math.min(180, parseInt(document.getElementById(id)?.value) || 0));
  const s = document.getElementById('rackTestSlider');
  if (s) s.value = v;
  onRackTestSlide(v);
}

function useCurrentAsRack(which) {
  const s = document.getElementById('rackTestSlider');
  if (!s) return;
  const id = which === 'engaged' ? 'cfg_rack_engaged' : 'cfg_rack_released';
  const inp = document.getElementById(id);
  if (inp) inp.value = s.value;
  saveRackConfig();
}

function relaxRackServo() {
  fetch('/api/control/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action: 13 })
  })
  .then(r => r.json())
  .then(res => { if (typeof showToast === 'function') showToast(res.msg); else showStatus(res.msg); })
  .catch(() => {});
}

function saveRackConfig() {
  const eng = Math.max(0, Math.min(180, parseInt(document.getElementById('cfg_rack_engaged')?.value) || 0));
  const rel = Math.max(0, Math.min(180, parseInt(document.getElementById('cfg_rack_released')?.value) || 0));
  const inv = document.getElementById('cfg_rack_inverted')?.checked ?? true;
  updateRackBadge(inv);
  fetch('/api/control/rack/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ angle_engaged: eng, angle_released: rel, inverted: inv })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Calibração da cremalheira guardada!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function updateDrumPreview() {
  const d = parseFloat(document.getElementById('cfg_drum_diam')?.value) || 30.0;
  const circ = (Math.PI * d / 10.0).toFixed(1);
  const el = document.getElementById('cfg_drum_circ');
  if (el) el.innerText = circ + ' cm / volta';
}

function saveAnchorConfig() {
  const d = parseFloat(document.getElementById('cfg_drum_diam')?.value) || 30.0;
  const p = parseInt(document.getElementById('cfg_pulses_per_rev')?.value) || 1;
  updateDrumPreview();
  fetch('/api/control/anchor/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ diam_mm: d, pulses_per_rev: p })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Calibração do tambor guardada com sucesso!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function updateJoyCfgBadge(en) {
  const b = document.getElementById('joyCfgBadge');
  if (!b) return;
  b.innerText = en ? 'ATIVO (MONTADO)' : 'DESATIVADO (NÃO MONTADO)';
  b.style.background = en ? '#065f46' : '#78350f';
  b.style.color = en ? '#6ee7b7' : '#fde68a';
}

function saveJoystickConfig(en) {
  updateJoyCfgBadge(en);
  fetch('/api/control/joystick/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ joystick_enabled: !!en })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || (en ? 'Joystick físico ativado!' : 'Joystick físico desativado!');
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

let ledBrightTimer = null;

function updateLedBadge(txt, bg = '#3b0764', col = '#e9d5ff') {
  const b = document.getElementById('ledModeBadge');
  if (!b) return;
  b.innerText = 'MODO: ' + txt;
  b.style.background = bg;
  b.style.color = col;
}

function testLedMode(mode) {
  updateLedBadge(mode, mode === 'OFF' ? '#1e293b' : '#581c87', mode === 'OFF' ? 'var(--muted)' : '#f3e8ff');
  fetch('/api/control/leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ mode: mode })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || ('Modo LED: ' + mode);
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function testLedColor(r, g, b, label) {
  const lum = (r * 0.299 + g * 0.587 + b * 0.114);
  updateLedBadge('COR: ' + (label || (r + ',' + g + ',' + b)), 'rgb(' + r + ',' + g + ',' + b + ')', lum > 150 ? '#0f172a' : '#fff');
  fetch('/api/control/leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ mode: 'SOLID', r: r, g: g, b: b })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Cor aplicada na fita de LEDs!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function testLedHex(hex) {
  if (!hex || hex.length < 7) return;
  const r = parseInt(hex.slice(1, 3), 16) || 0;
  const g = parseInt(hex.slice(3, 5), 16) || 0;
  const b = parseInt(hex.slice(5, 7), 16) || 0;
  testLedColor(r, g, b, hex.toUpperCase());
}

function parsePct(v, def = 80) {
  const n = parseInt(v, 10);
  return Number.isNaN(n) ? def : Math.max(0, Math.min(100, n));
}

function onLedBrightSlide(v) {
  const pct = parsePct(v, 100);
  const el = document.getElementById('ledBrightVal');
  if (el) el.innerText = pct + '%';
  if (ledBrightTimer) clearTimeout(ledBrightTimer);
  ledBrightTimer = setTimeout(() => {
    fetch('/api/control/leds', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ brightness: pct })
    }).catch(() => {});
  }, 60);
}

function saveLedConfig() {
  const cnt = Math.max(1, Math.min(120, parseInt(document.getElementById('cfg_led_count')?.value, 10) || 8));
  const brt = parsePct(document.getElementById('cfg_led_bright')?.value, 100);
  fetch('/api/control/leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ count: cnt, brightness: brt, save: true })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Configuração da fita de LEDs guardada!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

// ----------------- Controlo do LED RGB da C6 (GPIO 8) -----------------
let c6LedBrightTimer = null;

function onC6LedBrightSlide(v) {
  const pct = parsePct(v, 80);
  const el = document.getElementById('c6LedBrightVal');
  if (el) el.innerText = pct + '%';
  const b = document.getElementById('c6LedBrtBadge');
  if (b) b.innerText = 'INTENSIDADE: ' + pct + '%';
  if (c6LedBrightTimer) clearTimeout(c6LedBrightTimer);
  c6LedBrightTimer = setTimeout(() => {
    fetch('/api/control/c6_led', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ brightness: pct })
    }).catch(() => {});
  }, 60);
}

function onC6LedBrightChange(v) {
  const pct = parsePct(v, 80);
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ brightness: pct, save: true })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || ('Intensidade do LED da C6: ' + pct + '%');
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function setC6LedBrightPreset(v) {
  const pct = parsePct(v, 80);
  const s = document.getElementById('cfg_c6_led_bright');
  if (s) s.value = pct;
  onC6LedBrightSlide(pct);
  onC6LedBrightChange(pct);
}

function updateC6ModeRowUI(m, hex) {
  if (!hex) return;
  const up = hex.toUpperCase();
  const inp = document.getElementById('cfg_c6_mode_color_' + m);
  if (inp) inp.value = up;
  const lbl = document.getElementById('c6ModeHexLbl_' + m);
  if (lbl) lbl.innerText = up;
  const dot = document.getElementById('c6ModeDot_' + m);
  if (dot) {
    dot.style.background = up;
    dot.style.boxShadow = '0 0 6px ' + up;
  }
}

function updateC6ActiveModeUI(modeIdx, modeStr) {
  const idx = (modeIdx >= 0 && modeIdx < 7) ? modeIdx : 0;
  const txtEl = document.getElementById('c6LedActiveModeTxt');
  if (txtEl && modeStr) txtEl.innerText = modeStr;
  const col = (document.getElementById('cfg_c6_mode_color_' + idx)?.value || '#06B6D4').toUpperCase();
  const actDot = document.getElementById('c6LedActiveDot');
  if (actDot) {
    actDot.style.background = col;
    actDot.style.boxShadow = '0 0 8px ' + col;
  }
  for (let i = 0; i < 7; i++) {
    const card = document.getElementById('c6ModeCard_' + i);
    if (card) {
      card.style.borderColor = (i === idx) ? '#10b981' : '#334155';
    }
  }
}

function onC6ModeColorPick(m, hex) {
  updateC6ModeRowUI(m, hex);
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ mode_index: m, hex: hex })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || ('Cor do modo ' + m + ' aplicada no LED da C6!');
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function testC6ModeColor(m) {
  const hex = document.getElementById('cfg_c6_mode_color_' + m)?.value || '#06B6D4';
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ test_hex: hex })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || ('A pré-visualizar a cor ' + hex + ' no LED da C6 (3s)!');
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function getC6ModeColorsFromUI() {
  const arr = [];
  for (let i = 0; i < 7; i++) {
    arr.push((document.getElementById('cfg_c6_mode_color_' + i)?.value || '#06B6D4').toUpperCase());
  }
  return arr;
}

function saveC6LedConfig() {
  const brt = parsePct(document.getElementById('cfg_c6_led_bright')?.value, 80);
  const colors = getC6ModeColorsFromUI();
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ brightness: brt, mode_colors: colors, save: true })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Configuração do LED RGB da C6 guardada!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function resetC6LedDefaults() {
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ reset_defaults: true })
  })
  .then(r => r.json())
  .then(res => {
    const brt = res.c6_led_brightness ?? 80;
    const s = document.getElementById('cfg_c6_led_bright');
    if (s) s.value = brt;
    const vEl = document.getElementById('c6LedBrightVal');
    if (vEl) vEl.innerText = brt + '%';
    const bEl = document.getElementById('c6LedBrtBadge');
    if (bEl) bEl.innerText = 'INTENSIDADE: ' + brt + '%';
    if (Array.isArray(res.c6_mode_colors)) {
      res.c6_mode_colors.forEach((c, i) => updateC6ModeRowUI(i, c));
    }
    const msg = res.msg || 'Cores padrão por modo do LED da C6 repostas!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

// ----------------- Animação e Sinalização Náutica por Modo (0..6) com Suporte a Combinações -----------------
const NAUTICAL_ANIM_DEFS = [
  { bit: 0x01, key: 'STROBE',  name: 'Strobe (2x Flash)', color: '#eab308' },
  { bit: 0x02, key: 'NAV',     name: 'NAV BB/EB',         color: '#10b981' },
  { bit: 0x04, key: 'BEACON',  name: 'Farol Âmbar',       color: '#0284c7' },
  { bit: 0x08, key: 'RAINBOW', name: 'Arco-Íris',         color: '#a855f7' },
  { bit: 0x10, key: 'CHASE',   name: 'Scanner Chase',     color: '#f97316' },
  { bit: 0x20, key: 'POLICE',  name: 'Emergência Pol.',   color: '#ef4444' },
  { bit: 0x40, key: 'BUOY',    name: 'Boia Regata',       color: '#ec4899' }
];
const ROVER_MODE_META = [
  { id: 0, title: '0 • IDLE (Standby)',           desc: 'Aguardando missão / motores parados',                 defMask: 0x04 },
  { id: 1, title: '1 • MANUAL (Comando)',         desc: 'Controlo manual ativo (Web / LoRa / Joystick)',      defMask: 0x02 },
  { id: 2, title: '2 • HOLD STATION (Manter)',    desc: 'Manutenção autónoma de posição GPS',                 defMask: 0x40 },
  { id: 3, title: '3 • ANCHORED (Ancorado)',      desc: 'Âncora lançada no fundo',                            defMask: 0x04 },
  { id: 4, title: '4 • GOTO TARGET (Navegar)',    desc: 'Navegação autónoma para Waypoint',                   defMask: 0x02 },
  { id: 5, title: '5 • RTL (Regresso Home)',      desc: 'Retorno automático ao ponto de partida',             defMask: 0x03 },
  { id: 6, title: '6 • FAILSAFE (Emergência)',    desc: 'Perda de sinal / paragem de segurança',              defMask: 0x21 }
];
let currentLedModeAnims = ROVER_MODE_META.map(m => m.defMask);

function describeAnimMask(mask) {
  if (!mask || mask === 0) return 'OFF (Desligado)';
  const parts = [];
  NAUTICAL_ANIM_DEFS.forEach(a => {
    if ((mask & a.bit) !== 0) parts.push(a.name);
  });
  return parts.length ? parts.join(' + ') : 'OFF';
}

function renderLedModeAnimsUI() {
  const grid = document.getElementById('ledModeAnimsGrid');
  if (!grid) return;
  grid.innerHTML = ROVER_MODE_META.map(m => {
    const mask = currentLedModeAnims[m.id] || 0;
    const isOff = (mask === 0);
    const chipsHtml = [
      `<button type="button" onclick="toggleLedModeAnimBit(${m.id}, 0)" style="padding:4px 9px;border-radius:999px;font-size:0.72rem;font-weight:700;cursor:pointer;border:1px solid ${isOff ? '#ef4444' : '#334155'};background:${isOff ? 'rgba(239,68,68,0.22)' : '#0f172a'};color:${isOff ? '#fca5a5' : '#94a3b8'};">OFF</button>`
    ].concat(NAUTICAL_ANIM_DEFS.map(a => {
      const active = (mask & a.bit) !== 0;
      return `<button type="button" onclick="toggleLedModeAnimBit(${m.id}, ${a.bit})" style="padding:4px 9px;border-radius:999px;font-size:0.72rem;font-weight:700;cursor:pointer;border:1px solid ${active ? a.color : '#334155'};background:${active ? a.color : '#0f172a'};color:${active ? '#ffffff' : '#94a3b8'};box-shadow:${active ? '0 0 8px ' + a.color + '66' : 'none'};">${a.name}</button>`;
    })).join('');
    return `
      <div id="ledModeAnimCard_${m.id}" style="background:rgba(2,6,23,0.65);border:1px solid #334155;border-radius:8px;padding:10px;">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:6px;margin-bottom:4px;">
          <div style="font-weight:700;font-size:0.82rem;color:var(--text);">${m.title}</div>
          <div style="display:flex;align-items:center;gap:6px;">
            <span id="ledModeAnimSummary_${m.id}" class="badge" style="background:#1e1b4b;color:#c4b5fd;font-size:0.68rem;">${describeAnimMask(mask)}</span>
            <button type="button" class="btn btn-secondary" style="padding:4px 8px;font-size:0.72rem;" onclick="testLedModeMask(${m.id})" title="Testar esta combinação na fita WS2812B"><i class="fa-solid fa-play"></i> Testar</button>
          </div>
        </div>
        <div style="font-size:0.71rem;color:var(--muted);margin-bottom:8px;">${m.desc}</div>
        <div style="display:flex;flex-wrap:wrap;gap:5px;" id="ledModeAnimChips_${m.id}">${chipsHtml}</div>
      </div>`;
  }).join('');
}

function toggleLedModeAnimBit(modeIdx, bit) {
  if (bit === 0) {
    currentLedModeAnims[modeIdx] = 0;
  } else {
    currentLedModeAnims[modeIdx] = (currentLedModeAnims[modeIdx] || 0) ^ bit;
  }
  renderLedModeAnimsUI();
}

function testLedModeMask(modeIdx) {
  const mask = currentLedModeAnims[modeIdx] || 0;
  fetch('/api/control/leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ test_mask: mask })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || ('A testar combinação (' + describeAnimMask(mask) + ') na fita WS2812B!');
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function saveLedModeAnims() {
  fetch('/api/control/leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ led_mode_anims: currentLedModeAnims, save: true })
  })
  .then(r => r.json())
  .then(res => {
    if (Array.isArray(res.led_mode_anims)) {
      currentLedModeAnims = res.led_mode_anims.map(v => parseInt(v, 10) & 0x7F);
      renderLedModeAnimsUI();
    }
    const msg = res.msg || 'Animações náuticas por modo guardadas no Rover!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function resetLedModeAnims() {
  if (!confirm('Repor o mapeamento náutico padrão de animações para os 7 modos de operação?')) return;
  fetch('/api/control/leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ reset_mode_anims: true })
  })
  .then(r => r.json())
  .then(res => {
    if (Array.isArray(res.led_mode_anims)) {
      currentLedModeAnims = res.led_mode_anims.map(v => parseInt(v, 10) & 0x7F);
      renderLedModeAnimsUI();
    }
    const msg = res.msg || 'Mapeamento náutico padrão reposto!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}
setTimeout(renderLedModeAnimsUI, 50);

// ----------------- Depuração e Calibração Bússola GY-BNO055 -----------------
function degToCardinal(d) {
  const dirs = ['N', 'NE', 'E', 'SE', 'S', 'SO', 'O', 'NO'];
  return dirs[Math.round(((d % 360) + 360) % 360 / 45) % 8];
}

function calColor(v) {
  return v >= 3 ? 'var(--green)' : (v >= 1 ? 'var(--yellow)' : 'var(--red)');
}

function pollCompassDebug() {
  if (window.otaInProgress) return;
  if (!document.getElementById('compassDebugCard') && !document.getElementById('c6LedCard')) return;
  fetch('/api/status')
    .then(r => r.json())
    .then(d => {
      if (!d || !d.gps) return;
      if (typeof updateC6ActiveModeUI === 'function' && d.actuators && d.actuators.motor_status !== undefined) {
        updateC6ActiveModeUI(d.actuators.motor_status, d.actuators.motor_status_str || 'IDLE');
      }
      const g = d.gps;
      const st = document.getElementById('cfgCmpStatusBadge');
      if (st) {
        st.innerText = g.compass_active ? 'ONLINE (MODO NDOF 9-EIXOS)' : 'OFFLINE (FALLBACK GPS COG)';
        st.style.background = g.compass_active ? '#064e3b' : '#78350f';
        st.style.color = g.compass_active ? '#a7f3d0' : '#fde68a';
        st.style.borderColor = g.compass_active ? '#059669' : '#b45309';
      }
      const i2c = document.getElementById('cfgCmpI2cBadge');
      if (i2c && g.compass_i2c_addr) {
        i2c.innerText = 'I2C: 0x' + g.compass_i2c_addr.toString(16).toUpperCase();
      }
      const h = (g.compass_heading !== undefined) ? g.compass_heading : (g.heading || 0);
      const elH = document.getElementById('cfgCmpHeading');
      if (elH) elH.innerText = h.toFixed(1) + '°';
      const elC = document.getElementById('cfgCmpCardDir');
      if (elC) elC.innerText = degToCardinal(h);
      const ndl = document.getElementById('cfgCmpNeedle');
      if (ndl) ndl.style.transform = 'rotate(' + h.toFixed(1) + 'deg)';
      const elRaw = document.getElementById('cfgCmpRaw');
      if (elRaw && g.compass_raw_heading !== undefined) elRaw.innerText = g.compass_raw_heading.toFixed(1) + '°';
      const elOff = document.getElementById('cfgCmpOffVal');
      if (elOff && g.compass_offset !== undefined) {
        elOff.innerText = g.compass_offset.toFixed(1) + '°';
        const inpOff = document.getElementById('cfg_cmp_offset');
        if (inpOff && document.activeElement !== inpOff) {
          inpOff.value = g.compass_offset.toFixed(1);
        }
      }
      const elSrc = document.getElementById('cfgCmpSource');
      if (elSrc) elSrc.innerText = g.compass_active ? 'GY-BNO055 (NDOF)' : 'GPS COG';
      const elR = document.getElementById('cfgCmpRoll');
      if (elR && g.roll !== undefined) elR.innerText = g.roll.toFixed(1) + '°';
      const elRS = document.getElementById('cfgRollSphere');
      if (elRS && g.roll !== undefined) {
        const rClamped = Math.max(-65, Math.min(65, g.roll || 0));
        elRS.style.transform = 'rotate(' + rClamped.toFixed(1) + 'deg)';
      }
      const elP = document.getElementById('cfgCmpPitch');
      if (elP && g.pitch !== undefined) elP.innerText = g.pitch.toFixed(1) + '°';
      const elPS = document.getElementById('cfgPitchSphere');
      if (elPS && g.pitch !== undefined) {
        const pClamped = Math.max(-65, Math.min(65, g.pitch || 0));
        elPS.style.transform = 'rotate(' + (-pClamped).toFixed(1) + 'deg)';
      }

      const cs = g.compass_cal_sys || 0;
      const cg = g.compass_cal_gyro || 0;
      const ca = g.compass_cal_accel || 0;
      const cm = g.compass_cal_mag || 0;
      const eS = document.getElementById('cfgCalSys');
      if (eS) { eS.innerText = cs + '/3'; eS.style.color = calColor(cs); }
      const eG = document.getElementById('cfgCalGyro');
      if (eG) { eG.innerText = cg + '/3'; eG.style.color = calColor(cg); }
      const eA = document.getElementById('cfgCalAccel');
      if (eA) { eA.innerText = ca + '/3'; eA.style.color = calColor(ca); }
      const eM = document.getElementById('cfgCalMag');
      if (eM) { eM.innerText = cm + '/3'; eM.style.color = calColor(cm); }

      const hint = document.getElementById('cfgCmpCalHint');
      if (hint) {
        if (!g.compass_active) {
          hint.innerText = 'Sensor não detetado em J_EXP';
          hint.style.color = 'var(--red)';
        } else if (cm >= 3 && cs >= 2) {
          hint.innerText = '✔ Calibração NDOF Ótima (3/3)';
          hint.style.color = 'var(--green)';
        } else {
          hint.innerText = 'Mova a boia em "8" para Mag 3/3';
          hint.style.color = 'var(--yellow)';
        }
      }
    })
    .catch(() => {});
}

setInterval(pollCompassDebug, 800);
setTimeout(pollCompassDebug, 250);

function cfgZeroCompass() {
  fetch('/api/compass/calibrate', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ zero: true })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Proa atual definida como 0.0° (Norte)!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
    setTimeout(pollCompassDebug, 250);
  })
  .catch(() => {});
}

function cfgResetCompassOffset() {
  const inp = document.getElementById('cfg_cmp_offset');
  if (inp) inp.value = '0.0';
  fetch('/api/compass/calibrate', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ offset: 0.0 })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Offset da bússola reposto a 0.0°!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
    setTimeout(pollCompassDebug, 250);
  })
  .catch(() => {});
}

function cfgSaveCompassOffset() {
  const v = parseFloat(document.getElementById('cfg_cmp_offset')?.value) || 0.0;
  fetch('/api/compass/calibrate', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ offset: v })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || ('Offset manual de ' + v.toFixed(1) + '° aplicado e guardado em NVS!');
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
    setTimeout(pollCompassDebug, 250);
  })
  .catch(() => {});
}

function cfgReinitCompass() {
  fetch('/api/compass/calibrate', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ reinit: true })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Re-scan I2C BNO055 solicitado ao Coprocessador C6!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
    setTimeout(pollCompassDebug, 450);
  })
  .catch(() => {});
}

function cfgDiagCompass() {
  fetch('/api/compass/calibrate', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ diag: true })
  })
  .then(r => r.json())
  .then(res => {
    const msg = res.msg || 'Diagnóstico BNO055 enviado para a Consola de Sistema!';
    if (typeof showToast === 'function') showToast(msg);
    showStatus(msg);
  })
  .catch(() => {});
}

function loadConfig() {
  fetch('/api/rover/config')
    .then(r => r.json())
    .then(data => {
      if (document.getElementById('cfg_id')) {
        document.getElementById('cfg_id').value = data.rover_id || 1;
        updateIdPreview(data.rover_id || 1);
      }
      if (data.mac_address && document.getElementById('cfg_mac')) {
        document.getElementById('cfg_mac').value = data.mac_address;
      }
      if (document.getElementById('cfg_bright')) {
        document.getElementById('cfg_bright').value = data.screen_brightness ?? 80;
        const dVal = document.getElementById('brightDisplayVal');
        if (dVal) dVal.innerText = (data.screen_brightness ?? 80) + '%';
        const bVal = document.getElementById('brightValBadge');
        if (bVal) bVal.innerText = (data.screen_brightness ?? 80) + '%';
      }
      if (document.getElementById('cfg_ssid')) {
        document.getElementById('cfg_ssid').value = data.ap_ssid || 'WindDragon-AP';
      }
      if (document.getElementById('cfg_pass')) {
        document.getElementById('cfg_pass').value = data.ap_password || '12345678';
      }
      if (data.joystick_enabled !== undefined && document.getElementById('cfg_joystick_enabled')) {
        document.getElementById('cfg_joystick_enabled').checked = !!data.joystick_enabled;
        if (typeof updateJoyCfgBadge === 'function') updateJoyCfgBadge(!!data.joystick_enabled);
      }
      if (data.rack_angle_engaged !== undefined && document.getElementById('cfg_rack_engaged')) {
        document.getElementById('cfg_rack_engaged').value = data.rack_angle_engaged;
        const rs = document.getElementById('rackTestSlider');
        if (rs) rs.value = data.rack_angle_engaged;
      }
      if (data.rack_angle_released !== undefined && document.getElementById('cfg_rack_released')) {
        document.getElementById('cfg_rack_released').value = data.rack_angle_released;
      }
      if (data.rack_inverted !== undefined && document.getElementById('cfg_rack_inverted')) {
        document.getElementById('cfg_rack_inverted').checked = !!data.rack_inverted;
        if (typeof updateRackBadge === 'function') updateRackBadge(!!data.rack_inverted);
        const ang = data.rack_angle_engaged ?? 0;
        const eff = data.rack_inverted ? (180 - ang) : ang;
        const us = Math.round(1000 + (eff / 180.0) * 1000);
        const rl = document.getElementById('rackLiveAngleVal');
        if (rl) rl.innerText = ang + '° (' + us + ' µs)';
      }
      if (data.anchor_drum_diam_mm !== undefined && document.getElementById('cfg_drum_diam')) {
        document.getElementById('cfg_drum_diam').value = data.anchor_drum_diam_mm;
        if (typeof updateDrumPreview === 'function') updateDrumPreview();
      }
      if (data.anchor_pulses_per_rev !== undefined && document.getElementById('cfg_pulses_per_rev')) {
        document.getElementById('cfg_pulses_per_rev').value = data.anchor_pulses_per_rev;
      }
      if (data.led_count !== undefined && document.getElementById('cfg_led_count')) {
        document.getElementById('cfg_led_count').value = data.led_count;
      }
      if (data.led_brightness !== undefined && document.getElementById('cfg_led_bright')) {
        document.getElementById('cfg_led_bright').value = data.led_brightness;
        const lbv = document.getElementById('ledBrightVal');
        if (lbv) lbv.innerText = data.led_brightness + '%';
      }
      if (data.led_mode && typeof updateLedBadge === 'function') {
        updateLedBadge(data.led_mode, data.led_mode === 'OFF' ? '#1e293b' : '#581c87', data.led_mode === 'OFF' ? 'var(--muted)' : '#f3e8ff');
      }
      if (data.c6_led_brightness !== undefined && document.getElementById('cfg_c6_led_bright')) {
        document.getElementById('cfg_c6_led_bright').value = data.c6_led_brightness;
        const c6bv = document.getElementById('c6LedBrightVal');
        if (c6bv) c6bv.innerText = data.c6_led_brightness + '%';
        const c6bb = document.getElementById('c6LedBrtBadge');
        if (c6bb) c6bb.innerText = 'INTENSIDADE: ' + data.c6_led_brightness + '%';
      }
      if (Array.isArray(data.c6_mode_colors) && typeof updateC6ModeRowUI === 'function') {
        data.c6_mode_colors.forEach((c, idx) => updateC6ModeRowUI(idx, c));
      }
      if (Array.isArray(data.led_mode_anims) && data.led_mode_anims.length === 7 && typeof currentLedModeAnims !== 'undefined' && typeof renderLedModeAnimsUI === 'function') {
        for (let i = 0; i < 7; i++) {
          currentLedModeAnims[i] = parseInt(data.led_mode_anims[i], 10) & 0x7F;
        }
        renderLedModeAnimsUI();
      }
      if (data.motor_status !== undefined && typeof updateC6ActiveModeUI === 'function') {
        updateC6ActiveModeUI(data.motor_status, data.motor_status_str || 'IDLE');
      }
      if (document.getElementById('summaryId')) document.getElementById('summaryId').innerText = 'Rover-' + (data.rover_id || 1);
      if (document.getElementById('summarySsid')) document.getElementById('summarySsid').innerText = data.ap_ssid || 'WindDragon-AP';
      if (data.version_lafvin && document.getElementById('fwLafvinVer')) document.getElementById('fwLafvinVer').innerText = data.version_lafvin;
      if (data.version_c6 && document.getElementById('fwC6Ver')) document.getElementById('fwC6Ver').innerText = data.version_c6;
    })
    .catch(() => {});
}

function saveAllConfig(e) {
  e.preventDefault();
  const payload = {};
  if (document.getElementById('cfg_id')) payload.rover_id = parseInt(document.getElementById('cfg_id').value);
  if (document.getElementById('cfg_bright')) payload.screen_brightness = parseInt(document.getElementById('cfg_bright').value);
  if (document.getElementById('cfg_ssid')) payload.ap_ssid = document.getElementById('cfg_ssid').value;
  if (document.getElementById('cfg_pass')) payload.ap_password = document.getElementById('cfg_pass').value;
  if (document.getElementById('cfg_joystick_enabled')) payload.joystick_enabled = document.getElementById('cfg_joystick_enabled').checked;
  if (document.getElementById('cfg_rack_engaged')) payload.rack_angle_engaged = parseInt(document.getElementById('cfg_rack_engaged').value);
  if (document.getElementById('cfg_rack_released')) payload.rack_angle_released = parseInt(document.getElementById('cfg_rack_released').value);
  if (document.getElementById('cfg_rack_inverted')) payload.rack_inverted = document.getElementById('cfg_rack_inverted').checked;
  if (document.getElementById('cfg_drum_diam')) payload.anchor_drum_diam_mm = parseFloat(document.getElementById('cfg_drum_diam').value);
  if (document.getElementById('cfg_pulses_per_rev')) payload.anchor_pulses_per_rev = parseInt(document.getElementById('cfg_pulses_per_rev').value);
  if (document.getElementById('cfg_led_count')) payload.led_count = parseInt(document.getElementById('cfg_led_count').value);
  if (document.getElementById('cfg_led_bright')) payload.led_brightness = parseInt(document.getElementById('cfg_led_bright').value);
  if (document.getElementById('cfg_c6_led_bright')) {
    payload.c6_led_brightness = parseInt(document.getElementById('cfg_c6_led_bright').value);
    if (typeof getC6ModeColorsFromUI === 'function') payload.c6_mode_colors = getC6ModeColorsFromUI();
  }
  if (document.getElementById('ledModeAnimsGrid') && typeof currentLedModeAnims !== 'undefined') {
    payload.led_mode_anims = currentLedModeAnims;
  }

  fetch('/api/rover/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload)
  })
  .then(r => r.json())
  .then(res => {
    if (res.success) {
      showStatus('Configurações guardadas com sucesso no /config.json e na NVS!');
      loadConfig();
    } else {
      showStatus('Erro ao guardar configurações: ' + (res.error || 'Erro desconhecido'), true);
    }
  })
  .catch(err => {
    showStatus('Falha de rede ao comunicar com o Rover', true);
  });
}

// ----------------- Funções OTA Dual ESP32-C6 -----------------
function otaLog(msg, color) {
  const c = document.getElementById('otaLogConsole');
  if (!c) return;
  const line = document.createElement('div');
  line.innerText = '[' + new Date().toLocaleTimeString() + '] ' + msg;
  if (color) line.style.color = color;
  c.appendChild(line);
  c.scrollTop = c.scrollHeight;
}

function setOtaProgress(pct, title, isSpin = true) {
  const pBar = document.getElementById('otaProgressBar');
  const pTxt = document.getElementById('otaPercentText');
  const tEl  = document.getElementById('otaStepTitle');
  if (pBar) pBar.style.width = Math.min(100, Math.max(0, pct)) + '%';
  if (pTxt) pTxt.innerText = Math.round(pct) + '%';
  if (tEl && title) {
    tEl.innerHTML = (isSpin ? '<i class="fa-solid fa-spinner fa-spin"></i> ' : '') + title;
  }
}

let otaPollTimer = null;
let otaLastLogId = 0;

function stopOtaPolling() {
  if (otaPollTimer) {
    clearInterval(otaPollTimer);
    otaPollTimer = null;
  }
}

async function cancelRoverOta() {
  stopOtaPolling();
  otaLog('A solicitar cancelamento de OTA e restauro do ecrã LCD...', '#f59e0b');
  try {
    await fetch('/api/ota/cancel', { method: 'POST' });
    otaLog('✔ OTA cancelado e ecrã restaurado.', '#10b981');
  } catch (e) {
    otaLog('Aviso ao cancelar OTA: ' + e.message, '#f59e0b');
  }
  window.otaInProgress = false;
  setOtaProgress(0, 'OTA Cancelado.', false);
}

function uploadFileXhr(url, file, onProgress) {
  return new Promise((resolve) => {
    const xhr = new XMLHttpRequest();
    xhr.open('POST', url, true);
    xhr.timeout = 120000;
    xhr.upload.onprogress = function(e) {
      if (e.lengthComputable && e.total > 0 && onProgress) {
        onProgress(e.loaded, e.total);
      }
    };
    xhr.onload = function() {
      resolve({ status: xhr.status, responseText: xhr.responseText });
    };
    xhr.onerror = function() {
      resolve({ status: 0, responseText: 'Falha de rede no envio do ficheiro' });
    };
    xhr.ontimeout = function() {
      resolve({ status: 408, responseText: 'Timeout no envio do ficheiro' });
    };
    const formData = new FormData();
    formData.append('file', file, file.name);
    xhr.send(formData);
  });
}

function startOtaRebootCountdown() {
  let count = 6;
  setOtaProgress(100, '✔ Concluído! A reiniciar Rover... (' + count + 's)', false);
  const timer = setInterval(() => {
    count--;
    if (count > 0) {
      setOtaProgress(100, 'A reiniciar Rover... (' + count + 's)', false);
    } else {
      clearInterval(timer);
      window.location.reload();
    }
  }, 1000);
}

function applyOtaStatus(s) {
  if (!s) return;
  if (Array.isArray(s.logs)) {
    const colors = ['#94a3b8', '#10b981', '#f59e0b', '#ef4444'];
    for (const entry of s.logs) {
      if (entry.id > otaLastLogId) {
        otaLastLogId = entry.id;
        otaLog(entry.msg, colors[entry.level] || '#94a3b8');
      }
    }
  }
  if (typeof s.last_log_id === 'number' && s.last_log_id > otaLastLogId) {
    otaLastLogId = s.last_log_id;
  }

  const pct = (typeof s.progress === 'number') ? Math.max(20, s.progress) : 20;
  const title = s.step || s.detail || 'A processar OTA no Waveshare...';
  const isSpin = (s.state !== 'DONE' && s.state !== 'ERROR' && s.state !== 'IDLE');
  setOtaProgress(pct, title, isSpin);

  if (s.state === 'DONE') {
    stopOtaPolling();
    window.otaInProgress = false;
    if (s.rebooting) {
      startOtaRebootCountdown();
    } else {
      setOtaProgress(100, '✔ Atualização concluída com sucesso!', false);
    }
    loadOtaSdVersions();
  } else if (s.state === 'ERROR') {
    stopOtaPolling();
    window.otaInProgress = false;
    setOtaProgress(pct, '✖ ' + (s.error || 'Erro no OTA'), false);
    loadOtaSdVersions();
  }
}

function startOtaStatusPolling() {
  stopOtaPolling();
  const pollOnce = async () => {
    try {
      const res = await fetch('/api/ota/status?since=' + otaLastLogId);
      if (!res.ok) return;
      const json = await res.json();
      applyOtaStatus(json);
    } catch (e) {}
  };
  pollOnce();
  otaPollTimer = setInterval(pollOnce, 800);
}

async function onOtaFileSelected(file) {
  if (!file) return;
  stopOtaPolling();
  otaLastLogId = 0;
  window.otaInProgress = true;

  const panel = document.getElementById('otaProgressPanel');
  if (panel) panel.style.display = 'block';
  const consoleEl = document.getElementById('otaLogConsole');
  if (consoleEl) consoleEl.innerHTML = '';

  const kb = Math.round(file.size / 1024);
  setOtaProgress(2, 'A enviar ' + file.name + ' para o Master Waveshare...');
  otaLog('Ficheiro selecionado: ' + file.name + ' (' + kb + ' KB)');
  otaLog('A transferir pacote único diretamente para o MicroSD do Waveshare...', '#06b6d4');

  const res = await uploadFileXhr('/api/ota/package', file, (loaded, total) => {
    const pct = Math.max(2, Math.round((loaded / total) * 20));
    setOtaProgress(pct, 'A enviar para o Waveshare (' + Math.round(loaded / 1024) + '/' + Math.round(total / 1024) + ' KB)...');
  });

  if (res.status === 200) {
    otaLog('✔ Ficheiro recebido pelo Waveshare! A acompanhar execução autónoma...', '#10b981');
    startOtaStatusPolling();
    return;
  }

  // Fallback de arranque único se o Master ainda estiver em firmware antigo (sem /api/ota/package)
  if (res.status === 404) {
    const lname = file.name.toLowerCase();
    if (lname.endsWith('.bin') && !lname.includes('c6')) {
      otaLog('Firmware antigo detetado no Master — a usar endpoint legado /api/ota/lafvin para atualizar o Master...', '#f59e0b');
      const legacy = await uploadFileXhr('/api/ota/lafvin', file, (loaded, total) => {
        const pct = 10 + Math.round((loaded / total) * 85);
        setOtaProgress(pct, 'A gravar Master Lafvin (' + Math.round(loaded / 1024) + '/' + Math.round(total / 1024) + ' KB)...');
      });
      if (legacy.status === 200) {
        window.otaInProgress = false;
        otaLog('★ Master atualizado! Depois de reiniciar já pode enviar o .zip completo.', '#10b981');
        startOtaRebootCountdown();
      } else {
        window.otaInProgress = false;
        otaLog('ERRO na atualização do Master: ' + legacy.responseText, '#ef4444');
        setOtaProgress(0, 'Falha na atualização', false);
      }
      return;
    }
    window.otaInProgress = false;
    otaLog('ERRO: O firmware atual no Master Waveshare ainda não suporta OTA autónomo (/api/ota/package).', '#ef4444');
    otaLog('Solução (1x): Atualize o Master primeiro enviando apenas o ficheiro lafvin.bin (ou via USB) e depois envie o rover_firmware.zip.', '#f59e0b');
    setOtaProgress(0, 'Atualize o Master Lafvin primeiro (1x)', false);
    return;
  }

  window.otaInProgress = false;
  let errMsg = res.responseText || ('HTTP ' + res.status);
  try {
    const j = JSON.parse(res.responseText);
    if (j && j.error) errMsg = j.error;
  } catch (e) {}
  otaLog('ERRO ao enviar pacote: ' + errMsg, '#ef4444');
  setOtaProgress(0, 'Falha no envio do pacote', false);
}

function otaEscHtml(str) {
  return String(str || '').replace(/[&<>"']/g, (c) => ({
    '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
  }[c]));
}

async function loadOtaSdVersions() {
  const listEl = document.getElementById('otaSdVersionsList');
  if (!listEl) return;
  listEl.innerHTML = '<div style="color:var(--muted);">A ler versões no MicroSD...</div>';
  try {
    const res = await fetch('/api/ota/versions');
    if (!res.ok) {
      listEl.innerHTML = '<div style="color:#f59e0b;">Endpoint /api/ota/versions ainda não disponível neste firmware.</div>';
      return;
    }
    const data = await res.json();
    if (!data.sd_ready) {
      listEl.innerHTML = '<div style="color:#ef4444;"><i class="fa-solid fa-triangle-exclamation"></i> Cartão MicroSD não disponível no Master.</div>';
      return;
    }
    const versions = Array.isArray(data.versions) ? data.versions : [];
    if (versions.length === 0) {
      listEl.innerHTML = '<div style="color:var(--muted);">Nenhuma versão extraída guardada em <code>/firmware/</code> no MicroSD.</div>';
      return;
    }
    const curLaf = String(data.current_lafvin || '').toLowerCase();
    const curC6 = String(data.current_c6 || '').toLowerCase();

    listEl.innerHTML = versions.map((v) => {
      const idEsc = otaEscHtml(v.id);
      const verLabel = otaEscHtml(v.version || v.id);
      const isCurLaf = curLaf && curLaf !== '--' && String(v.version || '').toLowerCase() === curLaf;
      const isCurC6 = curC6 && curC6 !== '--' && String(v.version || '').toLowerCase() === curC6;
      const activeTags = [];
      if (isCurLaf) activeTags.push('<span class="badge" style="background:rgba(16,185,129,0.16);color:#10b981;font-size:0.7rem;">Lafvin Ativo</span>');
      if (isCurC6) activeTags.push('<span class="badge" style="background:rgba(245,158,11,0.16);color:#f59e0b;font-size:0.7rem;">C6 Ativo</span>');

      const metaParts = [];
      if (v.created_at) metaParts.push(otaEscHtml(v.created_at));
      if (v.has_c6) metaParts.push('c6.bin: ' + v.c6_kb + ' KB');
      if (v.has_lafvin) metaParts.push('lafvin.bin: ' + v.lafvin_kb + ' KB');

      const btns = [];
      if (v.has_c6 && v.has_lafvin) {
        btns.push('<button type="button" class="btn btn-primary" data-ver="' + idEsc + '" data-target="both" onclick="applyOtaFromSd(this.dataset.ver, this.dataset.target)" style="padding:6px 11px;font-size:0.76rem;"><i class="fa-solid fa-play"></i> Aplicar Ambos</button>');
      }
      if (v.has_c6) {
        btns.push('<button type="button" class="btn btn-secondary" data-ver="' + idEsc + '" data-target="c6" onclick="applyOtaFromSd(this.dataset.ver, this.dataset.target)" style="padding:6px 11px;font-size:0.76rem;"><i class="fa-solid fa-satellite-dish"></i> Só C6</button>');
      }
      if (v.has_lafvin) {
        btns.push('<button type="button" class="btn btn-secondary" data-ver="' + idEsc + '" data-target="lafvin" onclick="applyOtaFromSd(this.dataset.ver, this.dataset.target)" style="padding:6px 11px;font-size:0.76rem;"><i class="fa-solid fa-microchip"></i> Só Lafvin</button>');
      }
      btns.push('<button type="button" class="btn btn-danger" data-ver="' + idEsc + '" onclick="deleteOtaSdVersion(this.dataset.ver)" style="padding:6px 10px;font-size:0.76rem;" title="Apagar versão do MicroSD"><i class="fa-solid fa-trash"></i></button>');

      return '<div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap;background:rgba(2,6,23,0.65);border:1px solid var(--card-border);border-radius:8px;padding:10px 12px;">' +
        '<div>' +
          '<div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">' +
            '<span style="font-weight:700;color:var(--primary);font-size:0.92rem;">' + verLabel + '</span>' +
            activeTags.join('') +
          '</div>' +
          '<div style="font-size:0.74rem;color:var(--muted);margin-top:3px;">' + metaParts.join(' &bull; ') + '</div>' +
        '</div>' +
        '<div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap;">' + btns.join('') + '</div>' +
      '</div>';
    }).join('');
  } catch (e) {
    listEl.innerHTML = '<div style="color:#ef4444;">Erro ao listar versões do MicroSD: ' + otaEscHtml(e.message) + '</div>';
  }
}

async function applyOtaFromSd(versionId, target) {
  if (!versionId) return;
  const label = target === 'c6' ? 'Coprocessador C6' : (target === 'lafvin' ? 'Master Lafvin' : 'C6 + Master Lafvin');
  if (!confirm('Aplicar firmware "' + versionId + '" (' + label + ') a partir do MicroSD?')) return;

  stopOtaPolling();
  otaLastLogId = 0;
  window.otaInProgress = true;

  const panel = document.getElementById('otaProgressPanel');
  if (panel) panel.style.display = 'block';
  const consoleEl = document.getElementById('otaLogConsole');
  if (consoleEl) consoleEl.innerHTML = '';

  setOtaProgress(25, 'A iniciar OTA a partir do MicroSD (' + versionId + ')...');
  otaLog('A iniciar aplicação de "' + versionId + '" (alvo: ' + label + ') a partir do MicroSD...', '#06b6d4');

  try {
    const res = await fetch('/api/ota/apply', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ version: versionId, target: target || 'both' })
    });
    const j = await res.json().catch(() => ({}));
    if (res.ok && j.success) {
      otaLog('✔ OTA iniciado no Master Waveshare! A acompanhar progresso...', '#10b981');
      startOtaStatusPolling();
    } else {
      window.otaInProgress = false;
      const err = j.error || ('HTTP ' + res.status);
      otaLog('ERRO ao iniciar OTA do SD: ' + err, '#ef4444');
      setOtaProgress(0, '✖ ' + err, false);
    }
  } catch (e) {
    window.otaInProgress = false;
    otaLog('ERRO de rede ao iniciar OTA do SD: ' + e.message, '#ef4444');
    setOtaProgress(0, 'Falha de comunicação', false);
  }
}

async function deleteOtaSdVersion(versionId) {
  if (!versionId) return;
  if (!confirm('Apagar os binários da versão "' + versionId + '" do MicroSD?')) return;
  try {
    const res = await fetch('/api/ota/versions/delete', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ version: versionId })
    });
    const j = await res.json().catch(() => ({}));
    if (!res.ok || !j.success) {
      alert('Erro ao apagar versão: ' + (j.error || ('HTTP ' + res.status)));
    }
    loadOtaSdVersions();
  } catch (e) {
    alert('Erro de rede ao apagar versão: ' + e.message);
  }
}

document.addEventListener('DOMContentLoaded', async () => {
  loadOtaSdVersions();
  const panel = document.getElementById('otaProgressPanel');
  if (!panel) return;
  try {
    const r = await fetch('/api/ota/status?since=0');
    if (r.ok) {
      const s = await r.json();
      if (s && s.active) {
        panel.style.display = 'block';
        window.otaInProgress = true;
        applyOtaStatus(s);
        startOtaStatusPolling();
      }
    }
  } catch (e) {}
});

// ----------------- Painéis Colapsáveis (Configurações do Rover) -----------------
const CFG_COLLAPSE_STORAGE_KEY = 'wd_rover_cfg_collapsed_v1';
const supportsBeforeMatch = (typeof HTMLElement !== 'undefined') && ('onbeforematch' in HTMLElement.prototype);

function getSavedCollapsedPanels() {
  try {
    const raw = localStorage.getItem(CFG_COLLAPSE_STORAGE_KEY);
    return raw ? JSON.parse(raw) : {};
  } catch (e) {
    return {};
  }
}

function saveCollapsedPanelsState(map) {
  try {
    localStorage.setItem(CFG_COLLAPSE_STORAGE_KEY, JSON.stringify(map));
  } catch (e) {}
}

function setCardCollapsed(card, collapsed, persist = true) {
  if (!card) return;
  const body = card.querySelector(':scope > .collapsible-card-body');
  const btn = card.querySelector(':scope > .card-title .card-collapse-btn');
  if (!body || !btn) return;

  if (collapsed) {
    card.classList.add('is-collapsed');
    btn.setAttribute('aria-expanded', 'false');
    btn.title = 'Expandir painel';
    if (supportsBeforeMatch) {
      body.setAttribute('hidden', 'until-found');
    } else {
      body.hidden = true;
    }
  } else {
    card.classList.remove('is-collapsed');
    btn.setAttribute('aria-expanded', 'true');
    btn.title = 'Colapsar painel';
    body.removeAttribute('hidden');
  }

  if (persist && card.dataset.panelKey) {
    const state = getSavedCollapsedPanels();
    if (collapsed) {
      state[card.dataset.panelKey] = 1;
    } else {
      delete state[card.dataset.panelKey];
    }
    saveCollapsedPanelsState(state);
  }
}

function setAllConfigPanels(collapsed) {
  const cards = document.querySelectorAll('main.container .card.collapsible-card');
  const state = {};
  cards.forEach(card => {
    setCardCollapsed(card, collapsed, false);
    if (collapsed && card.dataset.panelKey) {
      state[card.dataset.panelKey] = 1;
    }
  });
  saveCollapsedPanelsState(state);
}

function initCollapsibleConfigPanels() {
  const container = document.querySelector('main.container') || document.body;
  const cards = container.querySelectorAll('.card');
  const savedState = getSavedCollapsedPanels();

  cards.forEach((card, idx) => {
    if (card.classList.contains('collapsible-card')) return;
    const titleEl = card.querySelector(':scope > .card-title');
    if (!titleEl) return;

    const panelKey = card.id || ('cfg_card_' + idx);
    const bodyId = 'cfg_panel_body_' + idx;
    card.dataset.panelKey = panelKey;
    card.classList.add('collapsible-card');

    const bodyEl = document.createElement('div');
    bodyEl.className = 'collapsible-card-body';
    bodyEl.id = bodyId;

    const innerEl = document.createElement('div');
    innerEl.className = 'collapsible-card-inner';

    let sibling = titleEl.nextSibling;
    while (sibling) {
      const next = sibling.nextSibling;
      innerEl.appendChild(sibling);
      sibling = next;
    }
    bodyEl.appendChild(innerEl);
    card.appendChild(bodyEl);

    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'card-collapse-btn';
    btn.setAttribute('aria-expanded', 'true');
    btn.setAttribute('aria-controls', bodyId);
    btn.setAttribute('aria-label', 'Alternar visibilidade do painel');
    btn.title = 'Colapsar painel';
    btn.innerHTML = '<i class="fa-solid fa-chevron-down card-collapse-icon" aria-hidden="true"></i>';

    let rightWrap = titleEl.querySelector(':scope > .card-title-right');
    if (!rightWrap) {
      rightWrap = document.createElement('div');
      rightWrap.className = 'card-title-right';
      const extraChildren = Array.from(titleEl.children).slice(1);
      extraChildren.forEach(ch => {
        if (ch.tagName === 'DIV' && !ch.id && !ch.className) {
          Array.from(ch.children).forEach(grandChild => rightWrap.appendChild(grandChild));
          ch.remove();
        } else {
          rightWrap.appendChild(ch);
        }
      });
      titleEl.appendChild(rightWrap);
    }
    rightWrap.appendChild(btn);

    btn.addEventListener('click', (e) => {
      e.stopPropagation();
      const isCollapsed = card.classList.contains('is-collapsed');
      setCardCollapsed(card, !isCollapsed, true);
    });

    titleEl.addEventListener('click', (e) => {
      if (e.target.closest('button:not(.card-collapse-btn), a, input, select, textarea, label, .switch')) {
        return;
      }
      const isCollapsed = card.classList.contains('is-collapsed');
      setCardCollapsed(card, !isCollapsed, true);
    });

    bodyEl.addEventListener('beforematch', () => {
      setCardCollapsed(card, false, true);
    });

    if (savedState[panelKey]) {
      setCardCollapsed(card, true, false);
    }
  });

  if (!supportsBeforeMatch) {
    document.querySelectorAll('[hidden="until-found"]').forEach((el) => {
      el.removeAttribute('hidden');
      const parentCard = el.closest('.collapsible-card');
      if (parentCard) {
        const b = parentCard.querySelector(':scope > .card-title .card-collapse-btn');
        if (b) b.setAttribute('aria-expanded', 'true');
        parentCard.classList.remove('is-collapsed');
      }
    });
  }

  const cfgForm = document.getElementById('configForm');
  if (cfgForm) {
    cfgForm.addEventListener('invalid', (e) => {
      const parentCard = e.target.closest('.collapsible-card');
      if (parentCard && parentCard.classList.contains('is-collapsed')) {
        setCardCollapsed(parentCard, false, true);
      }
    }, true);
  }

  const conToggle = document.getElementById('consoleToggle');
  if (conToggle) {
    conToggle.addEventListener('change', () => {
      if (conToggle.checked) {
        const conCard = conToggle.closest('.collapsible-card');
        if (conCard && conCard.classList.contains('is-collapsed')) {
          setCardCollapsed(conCard, false, true);
        }
      }
    });
  }
}

document.addEventListener('DOMContentLoaded', () => {
  initCollapsibleConfigPanels();
  loadConfig();
});
</script>
"""

# WiFi Manager Page
WIFI_CONTENT = """
<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-wifi"></i> Gestão de Redes Wi-Fi</span>
    <button onclick="scanNetworks()" id="scanBtn" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-rotate"></i> Procurar Redes
    </button>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Ligue o Rover ao router Wi-Fi do cais ou centro de comando para telemetria em tempo real e acesso local direto.
  </p>

  <div id="scanStatus" style="display:none;color:var(--primary);margin-bottom:12px;font-size:0.85rem;">
    <i class="fa-solid fa-rotate fa-spin"></i> A procurar redes Wi-Fi nas imediações...
  </div>

  <div id="networksList" style="overflow-x:auto;">
    <table>
      <thead>
        <tr>
          <th>Rede (SSID)</th>
          <th>Sinal</th>
          <th>Segurança</th>
          <th>Ação</th>
        </tr>
      </thead>
      <tbody id="scanTableBody">
        <tr><td colspan="4" style="text-align:center;color:var(--muted);">Clique em "Procurar Redes" para ver redes Wi-Fi disponíveis.</td></tr>
      </tbody>
    </table>
  </div>
</div>

<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-floppy-disk"></i> Redes Guardadas no Rover</span>
  </div>
  <div id="savedNetworksList" style="overflow-x:auto;">
    <table>
      <thead>
        <tr>
          <th>SSID</th>
          <th>Estado / Predefinição</th>
          <th>Ações</th>
        </tr>
      </thead>
      <tbody id="savedTableBody">
        <tr><td colspan="3" style="text-align:center;color:var(--muted);">A carregar redes guardadas...</td></tr>
      </tbody>
    </table>
  </div>
</div>

<!-- Modal Conectar -->
<div id="connectModal" class="modal-overlay">
  <div class="modal-card">
    <div class="card-title">
      <span><i class="fa-solid fa-plug"></i> Conectar à Rede Wi-Fi</span>
      <button onclick="closeConnectModal()" class="btn btn-secondary" style="padding:4px 8px;"><i class="fa-solid fa-xmark"></i></button>
    </div>
    <form onsubmit="submitConnect(event)">
      <div class="form-group">
        <label class="stat-label">Nome da Rede (SSID):</label>
        <input type="text" id="modalSsid" readonly style="background:#0b1120;color:var(--primary);">
      </div>
      <div class="form-group">
        <label class="stat-label">Palavra-passe:</label>
        <input type="password" id="modalPass" placeholder="Introduza a palavra-passe">
      </div>
      <div class="btn-group" style="justify-content:flex-end;margin-top:16px;">
        <button type="button" onclick="closeConnectModal()" class="btn btn-secondary">Cancelar</button>
        <button type="submit" class="btn btn-primary"><i class="fa-solid fa-plug"></i> Guardar e Ligar</button>
      </div>
    </form>
  </div>
</div>

<script>
function scanNetworks() {
  const status = document.getElementById('scanStatus');
  const tbody = document.getElementById('scanTableBody');
  status.style.display = 'block';
  tbody.innerHTML = '<tr><td colspan="4" style="text-align:center;color:var(--muted);"><i class="fa-solid fa-rotate fa-spin"></i> A varrer frequências 2.4 GHz...</td></tr>';

  fetch('/api/scan')
    .then(r => r.json())
    .then(networks => {
      status.style.display = 'none';
      if (!networks || networks.length === 0) {
        tbody.innerHTML = '<tr><td colspan="4" style="text-align:center;color:var(--yellow);">Nenhuma rede encontrada. Tente novamente.</td></tr>';
        return;
      }
      tbody.innerHTML = '';
      networks.forEach(n => {
        const tr = document.createElement('tr');

        const tdSsid = document.createElement('td');
        const strong = document.createElement('strong');
        strong.textContent = n.ssid;
        tdSsid.appendChild(strong);
        tr.appendChild(tdSsid);

        const tdRssi = document.createElement('td');
        tdRssi.textContent = n.rssi + ' dBm';
        tr.appendChild(tdRssi);

        const tdSec = document.createElement('td');
        tdSec.innerHTML = n.secure
          ? '<i class="fa-solid fa-lock" style="color:var(--yellow);"></i> Protegida'
          : '<i class="fa-solid fa-lock-open" style="color:var(--muted);"></i> Aberta';
        tr.appendChild(tdSec);

        const tdAct = document.createElement('td');
        const btn = document.createElement('button');
        btn.className = 'btn btn-primary';
        btn.style.cssText = 'padding:4px 10px;font-size:0.75rem;';
        btn.innerHTML = '<i class="fa-solid fa-plug"></i> Conectar';
        btn.addEventListener('click', () => openConnectModal(n.ssid));
        tdAct.appendChild(btn);
        tr.appendChild(tdAct);

        tbody.appendChild(tr);
      });
    })
    .catch(() => {
      status.style.display = 'none';
      tbody.innerHTML = '<tr><td colspan="4" style="text-align:center;color:var(--red);">Erro ao pesquisar redes.</td></tr>';
    });
}

function openConnectModal(ssid) {
  document.getElementById('modalSsid').value = ssid;
  document.getElementById('modalPass').value = '';
  document.getElementById('connectModal').style.display = 'flex';
}
function closeConnectModal() {
  document.getElementById('connectModal').style.display = 'none';
}

function submitConnect(e) {
  e.preventDefault();
  const ssid = document.getElementById('modalSsid').value;
  const pass = document.getElementById('modalPass').value;
  closeConnectModal();
  showToast('A enviar credenciais ao Rover...');

  fetch('/api/wifi/save', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ ssid: ssid, password: pass })
  })
  .then(r => r.json())
  .then(res => {
    showToast(res.msg || 'Rede guardada!');
    loadSavedNetworks();
  })
  .catch(() => showToast('Erro ao guardar rede Wi-Fi.'));
}

function loadSavedNetworks() {
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      const tbody = document.getElementById('savedTableBody');
      const curSsid = (data.wifi && !data.wifi.is_ap) ? data.wifi.ssid : '';
      if (!curSsid) {
        tbody.innerHTML = '<tr><td colspan="3" style="text-align:center;color:var(--muted);">Modo AP Ativo ou nenhuma rede conectada no momento.</td></tr>';
        return;
      }
      tbody.innerHTML = '<tr><td><strong>' + curSsid + '</strong></td><td><span class="badge badge-sta"><i class="fa-solid fa-circle-check"></i> Conectada</span></td><td><button onclick="disconnectWifi()" class="btn btn-secondary" style="padding:4px 8px;font-size:0.75rem;"><i class="fa-solid fa-rotate"></i> Reconectar</button></td></tr>';
    }).catch(() => {});
}

function disconnectWifi() {
  fetch('/api/wifi/reconnect', { method: 'POST' })
    .then(() => showToast('A reconectar...'));
}

document.addEventListener('DOMContentLoaded', () => {
  loadSavedNetworks();
  scanNetworks();
});
</script>
"""

# SD Explorer Page (Modern Grid / List dual view with breadcrumbs)
SD_CONTENT = """
<style>
.modal-overlay { display: none; position: fixed; inset: 0; background: rgba(0,0,0,0.75); backdrop-filter: blur(4px); z-index: 200; align-items: center; justify-content: center; padding: 16px; }
.modal-card { background: var(--card, #0f172a); border: 1px solid var(--card-border, #1e293b); border-radius: 14px; max-width: 600px; width: 100%; padding: 24px; box-shadow: 0 20px 25px -5px rgba(0,0,0,0.5); }
.explorer-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(130px, 1fr)); gap: 12px; margin-top: 16px; }
.explorer-card { background: var(--stat-box-bg, rgba(15,23,42,0.6)); border: 1px solid var(--card-border, #1e293b); border-radius: 10px; padding: 14px 10px; display: flex; flex-direction: column; align-items: center; text-align: center; cursor: pointer; transition: all 0.2s; position: relative; }
.explorer-card:hover { background: rgba(6, 182, 212, 0.08); border-color: var(--primary, #06b6d4); transform: translateY(-2px); }
.explorer-card-icon { font-size: 2.2rem; margin-bottom: 8px; }
.explorer-card-name { font-size: 0.85rem; font-weight: 600; word-break: break-all; max-width: 100%; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; }
.explorer-card-size { font-size: 0.72rem; color: var(--muted, #64748b); margin-top: 4px; }
.explorer-card-actions { display: flex; gap: 4px; margin-top: 8px; }
.explorer-card-actions button { background: var(--btn-secondary-bg, #1e293b); border: none; color: var(--btn-secondary-color, #cbd5e1); border-radius: 4px; padding: 4px 6px; font-size: 0.75rem; cursor: pointer; transition: all 0.2s; }
.explorer-card-actions button:hover { background: var(--primary, #06b6d4); color: #fff; }
.breadcrumb-bar { display: flex; align-items: center; gap: 6px; background: var(--nav-links-bg, #0f172a); padding: 8px 12px; border-radius: 8px; border: 1px solid var(--card-border, #1e293b); overflow-x: auto; white-space: nowrap; }
.breadcrumb-item { color: var(--muted, #64748b); cursor: pointer; font-size: 0.85rem; display: inline-flex; align-items: center; gap: 4px; }
.breadcrumb-item:hover { color: var(--primary, #06b6d4); }
.breadcrumb-sep { color: var(--card-border, #1e293b); }
</style>
<div class="card" style="margin-bottom:16px;">
  <div class="card-title" style="margin-bottom:12px;">
    <span><i class="fa-solid fa-sd-card"></i> Cartão MicroSD TF (SPI Bus)</span>
    <span id="sdBadge" class="badge badge-sta"><i class="fa-solid fa-circle-check"></i> Montado</span>
  </div>
  <div style="display:flex;justify-content:space-between;align-items:baseline;flex-wrap:wrap;gap:8px;font-size:0.875rem;margin-bottom:8px;">
    <span style="color:var(--muted);">
      Espaço Utilizado: <strong id="usedMb" style="color:var(--text);font-size:0.95rem;">-- MB</strong> de <span id="totalMb">-- MB</span> (<span id="usedPct">0%</span>)
    </span>
    <span style="color:var(--muted);">
      Livre: <strong id="freeMb" style="color:var(--green);font-size:0.95rem;">-- MB</strong>
    </span>
  </div>
  <div class="progress-bg" style="height:10px;margin-top:0;">
    <div id="sdProgressBar" class="progress-bar" style="width:0%;background:var(--primary);"></div>
  </div>
</div>

<div class="card">
  <!-- Toolbar -->
  <div style="display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:10px;margin-bottom:14px;">
    <div class="breadcrumb-bar" id="breadcrumbBar" style="flex:1;min-width:240px;">
      <span class="breadcrumb-item" onclick="changeDir('/')"><i class="fa-solid fa-house"></i> Raiz</span>
    </div>
    <div class="btn-group">
      <button onclick="toggleView('grid')" id="btnViewGrid" class="btn btn-secondary" style="padding:6px 12px;" title="Vista em Grelha">
        <i class="fa-solid fa-table-cells"></i>
      </button>
      <button onclick="toggleView('list')" id="btnViewList" class="btn btn-secondary" style="padding:6px 12px;" title="Vista em Lista">
        <i class="fa-solid fa-list"></i>
      </button>
      <button onclick="openMkdirModal()" class="btn btn-secondary" style="padding:6px 12px;">
        <i class="fa-solid fa-folder-plus"></i> Nova Pasta
      </button>
      <button onclick="openUploadModal()" class="btn btn-primary" style="padding:6px 12px;">
        <i class="fa-solid fa-cloud-arrow-up"></i> Carregar Ficheiro
      </button>
      <button onclick="refreshDir()" class="btn btn-secondary" style="padding:6px 12px;" title="Atualizar">
        <i class="fa-solid fa-rotate"></i>
      </button>
    </div>
  </div>

  <!-- Search Filter -->
  <div style="margin-bottom:14px;">
    <input type="text" id="filterInput" placeholder="Filtrar ficheiros e pastas por nome..." oninput="onFilterChange(this.value)" style="margin-top:0;">
  </div>

  <!-- Views -->
  <div id="viewGrid" class="explorer-grid"></div>
  <div id="viewList" style="display:none;overflow-x:auto;">
    <table>
      <thead>
        <tr>
          <th>Nome</th>
          <th>Tamanho</th>
          <th>Tipo</th>
          <th style="text-align:right;">Ações</th>
        </tr>
      </thead>
      <tbody id="listTbody"></tbody>
    </table>
  </div>
</div>

<!-- Modal Nova Pasta -->
<div id="mkdirModal" class="modal-overlay">
  <div class="modal-card">
    <div class="card-title">
      <span><i class="fa-solid fa-folder-plus"></i> Criar Nova Pasta</span>
      <button onclick="closeModal('mkdirModal')" class="btn btn-secondary" style="padding:4px 8px;"><i class="fa-solid fa-xmark"></i></button>
    </div>
    <form onsubmit="submitMkdir(event)">
      <div class="form-group">
        <label class="stat-label">Caminho Atual:</label>
        <input type="text" id="mkdirCurrentPath" readonly style="background:#0b1120;color:var(--muted);">
      </div>
      <div class="form-group">
        <label class="stat-label">Nome da Nova Pasta:</label>
        <input type="text" id="mkdirName" required placeholder="ex: logs">
      </div>
      <div class="btn-group" style="justify-content:flex-end;margin-top:16px;">
        <button type="button" onclick="closeModal('mkdirModal')" class="btn btn-secondary">Cancelar</button>
        <button type="submit" class="btn btn-primary"><i class="fa-solid fa-folder-plus"></i> Criar Pasta</button>
      </div>
    </form>
  </div>
</div>

<!-- Modal Upload de Ficheiro -->
<div id="uploadModal" class="modal-overlay">
  <div class="modal-card">
    <div class="card-title">
      <span><i class="fa-solid fa-cloud-arrow-up"></i> Carregar Ficheiro para o Cartão SD</span>
      <button onclick="closeModal('uploadModal')" class="btn btn-secondary" style="padding:4px 8px;"><i class="fa-solid fa-xmark"></i></button>
    </div>
    <form onsubmit="submitUpload(event)">
      <div class="form-group">
        <label class="stat-label">Diretório de Destino:</label>
        <input type="text" id="uploadDestDir" readonly style="background:#0b1120;color:var(--muted);">
      </div>
      <div class="form-group">
        <label class="stat-label">Selecionar Ficheiro do Computador / Telemóvel:</label>
        <input type="file" id="uploadFileInput" required style="padding:8px;background:#0f172a;">
      </div>
      <div id="uploadProgressContainer" style="display:none;margin-top:12px;">
        <div class="stat-label" id="uploadProgressText">A enviar...</div>
        <div class="progress-bg"><div id="uploadProgressBar" class="progress-bar" style="width:0%;background:var(--primary);"></div></div>
      </div>
      <div class="btn-group" style="justify-content:flex-end;margin-top:16px;">
        <button type="button" onclick="closeModal('uploadModal')" class="btn btn-secondary">Cancelar</button>
        <button type="submit" id="uploadSubmitBtn" class="btn btn-primary"><i class="fa-solid fa-cloud-arrow-up"></i> Iniciar Upload</button>
      </div>
    </form>
  </div>
</div>

<!-- Modal Visualizador / Editor -->
<div id="viewerModal" class="modal-overlay">
  <div class="modal-card" style="max-width:800px;">
    <div class="card-title">
      <span id="viewerTitle"><i class="fa-solid fa-file-lines"></i> Ficheiro</span>
      <button onclick="closeModal('viewerModal')" class="btn btn-secondary" style="padding:4px 8px;"><i class="fa-solid fa-xmark"></i></button>
    </div>
    <div id="binaryNotice" style="display:none;padding:32px 20px;text-align:center;background:rgba(255,255,255,0.03);border:1px solid var(--border);border-radius:8px;margin-bottom:12px;">
      <div id="binaryIcon" style="font-size:3rem;margin-bottom:12px;"><i class="fa-solid fa-file"></i></div>
      <h3 id="binaryName" style="margin-bottom:6px;font-size:1.1rem;color:var(--text);">Ficheiro Binário</h3>
      <p style="color:var(--muted);font-size:0.85rem;margin-bottom:18px;">Este ficheiro não é um ficheiro de texto e não pode ser editado diretamente no browser.</p>
      <button type="button" onclick="downloadCurrentFile()" class="btn btn-primary" style="display:inline-flex;align-items:center;gap:8px;"><i class="fa-solid fa-download"></i> Descarregar Ficheiro</button>
    </div>
    <textarea id="viewerContent" rows="18" style="font-family:monospace;font-size:0.85rem;line-height:1.4;white-space:pre;"></textarea>
    <div class="btn-group" style="justify-content:space-between;margin-top:14px;">
      <span id="viewerPath" style="color:var(--muted);font-size:0.8rem;align-self:center;"></span>
      <div class="btn-group">
        <button type="button" onclick="closeModal('viewerModal')" class="btn btn-secondary">Fechar</button>
        <button type="button" id="viewerDownloadBtn" onclick="downloadCurrentFile()" class="btn btn-secondary"><i class="fa-solid fa-download"></i> Descarregar</button>
        <button type="button" id="viewerSaveBtn" onclick="saveEditedFile()" class="btn btn-primary"><i class="fa-solid fa-floppy-disk"></i> Guardar Alterações</button>
      </div>
    </div>
  </div>
</div>

<script>
if (typeof formatBytes === 'undefined') {
  window.formatBytes = function(bytes) {
    if (!bytes || bytes === 0) return '0 B';
    const k = 1024;
    const sizes = ['B', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(1)) + ' ' + sizes[i];
  };
}
if (typeof showToast === 'undefined') {
  window.showToast = function(msg, isError = false) {
    let t = document.getElementById('toast');
    if (!t) {
      t = document.createElement('div');
      t.id = 'toast';
      document.body.appendChild(t);
    }
    t.innerText = msg;
    t.style.background = isError ? '#ef4444' : '#10b981';
    t.style.color = '#fff';
    t.style.display = 'block';
    setTimeout(() => { t.style.display = 'none'; }, 3500);
  };
}

let currentDir = '/';
let allEntries = [];
let currentFilter = '';
let currentView = 'grid'; // 'grid' | 'list'

function toggleView(v) {
  currentView = v;
  document.getElementById('viewGrid').style.display = v === 'grid' ? 'grid' : 'none';
  document.getElementById('viewList').style.display = v === 'list' ? 'block' : 'none';
  document.getElementById('btnViewGrid').className = 'btn ' + (v === 'grid' ? 'btn-primary' : 'btn-secondary');
  document.getElementById('btnViewList').className = 'btn ' + (v === 'list' ? 'btn-primary' : 'btn-secondary');
}

function getFileIcon(name, isDir) {
  if (isDir) return '<i class="fa-solid fa-folder" style="color:var(--yellow);"></i>';
  const lower = name.toLowerCase();
  if (lower.endsWith('.html') || lower.endsWith('.htm')) return '<i class="fa-solid fa-file-code" style="color:var(--primary);"></i>';
  if (lower.endsWith('.css')) return '<i class="fa-solid fa-file-code" style="color:#38bdf8;"></i>';
  if (lower.endsWith('.js')) return '<i class="fa-solid fa-file-code" style="color:#facc15;"></i>';
  if (lower.endsWith('.json')) return '<i class="fa-solid fa-file-lines" style="color:#4ade80;"></i>';
  if (lower.endsWith('.csv') || lower.endsWith('.txt') || lower.endsWith('.log')) return '<i class="fa-solid fa-file-lines" style="color:var(--muted);"></i>';
  if (lower.endsWith('.woff2') || lower.endsWith('.woff') || lower.endsWith('.otf') || lower.endsWith('.ttf')) return '<i class="fa-solid fa-font" style="color:#c084fc;"></i>';
  if (lower.endsWith('.png') || lower.endsWith('.jpg') || lower.endsWith('.jpeg') || lower.endsWith('.svg') || lower.endsWith('.ico')) return '<i class="fa-solid fa-file-image" style="color:#f472b6;"></i>';
  if (lower.endsWith('.zip') || lower.endsWith('.tar') || lower.endsWith('.gz')) return '<i class="fa-solid fa-file-zipper" style="color:#fb923c;"></i>';
  return '<i class="fa-solid fa-file" style="color:var(--muted);"></i>';
}

function updateBreadcrumbs(dir) {
  const bar = document.getElementById('breadcrumbBar');
  if (dir === '/' || dir === '') {
    bar.innerHTML = '<span class="breadcrumb-item" onclick="changeDir(\\'/\\')"><i class="fa-solid fa-house"></i> Raiz (/)</span>';
    return;
  }
  const parts = dir.split('/').filter(p => p.length > 0);
  let html = '<span class="breadcrumb-item" onclick="changeDir(\\'/\\')"><i class="fa-solid fa-house"></i></span>';
  let accum = '';
  for (let i = 0; i < parts.length; i++) {
    accum += '/' + parts[i];
    html += '<span class="breadcrumb-sep">/</span>';
    const isLast = (i === parts.length - 1);
    if (isLast) {
      html += '<strong style="color:var(--text);font-size:0.85rem;">' + parts[i] + '</strong>';
    } else {
      const p = accum;
      html += '<span class="breadcrumb-item" onclick="changeDir(\\'' + p + '\\')">' + parts[i] + '</span>';
    }
  }
  bar.innerHTML = html;
}

function refreshDir() {
  fetch('/api/sd/list?dir=' + encodeURIComponent(currentDir))
    .then(r => r.json())
    .then(data => {
      const total = data.total_mb || 0;
      const used = data.used_mb || 0;
      const free = data.free_mb !== undefined ? data.free_mb : (total > used ? total - used : 0);
      const pct = total > 0 ? Math.min(100, Math.round((used / total) * 100)) : 0;
      if (document.getElementById('totalMb')) document.getElementById('totalMb').innerText = total + ' MB';
      if (document.getElementById('usedMb')) document.getElementById('usedMb').innerText = used + ' MB';
      if (document.getElementById('freeMb')) document.getElementById('freeMb').innerText = free + ' MB';
      if (document.getElementById('usedPct')) document.getElementById('usedPct').innerText = pct + '%';
      const bar = document.getElementById('sdProgressBar');
      if (bar) {
        bar.style.width = pct + '%';
        bar.style.background = pct > 90 ? 'var(--red)' : (pct > 75 ? 'var(--yellow)' : 'var(--primary)');
      }
      if (data.ready !== undefined) {
        const badge = document.getElementById('sdBadge');
        if (badge) {
          badge.className = 'badge ' + (data.ready ? 'badge-sta' : 'badge-ap');
          badge.innerHTML = data.ready ? '<i class="fa-solid fa-circle-check"></i> Montado' : '<i class="fa-solid fa-circle-exclamation"></i> Desconectado';
        }
      }
      currentDir = data.current_dir || currentDir;
      updateBreadcrumbs(currentDir);
      allEntries = data.files || [];
      renderExplorer();
    })
    .catch(() => {
      showToast('Erro ao listar diretório', true);
    });
}

function changeDir(dir) {
  currentDir = dir;
  refreshDir();
}

function onFilterChange(q) {
  currentFilter = q.trim().toLowerCase();
  renderExplorer();
}

function renderExplorer() {
  const filtered = allEntries.filter(e => {
    if (!currentFilter) return true;
    return e.name.toLowerCase().includes(currentFilter);
  });

  // Ordenar: pastas primeiro, depois ficheiros alfabeticamente
  filtered.sort((a, b) => {
    if (a.is_dir === b.is_dir) return a.name.localeCompare(b.name);
    return a.is_dir ? -1 : 1;
  });

  // Render Grelha
  const gridEl = document.getElementById('viewGrid');
  let gridHtml = '';

  // Se não estiver na raiz, adiciona item para subir
  if (currentDir !== '/' && !currentFilter) {
    const parentDir = currentDir.substring(0, currentDir.lastIndexOf('/')) || '/';
    gridHtml += '<div class="explorer-card" onclick="changeDir(\\'' + parentDir + '\\')">';
    gridHtml += '<div class="explorer-card-icon" style="color:var(--primary);"><i class="fa-solid fa-arrow-turn-up"></i></div>';
    gridHtml += '<div class="explorer-card-name">.. (Subir)</div>';
    gridHtml += '<div class="explorer-card-size">Diretório</div>';
    gridHtml += '</div>';
  }

  filtered.forEach(e => {
    gridHtml += '<div class="explorer-card" onclick="onItemClick(\\'' + e.path + '\\',' + e.is_dir + ')">';
    gridHtml += '<div class="explorer-card-icon">' + getFileIcon(e.name, e.is_dir) + '</div>';
    gridHtml += '<div class="explorer-card-name" title="' + e.name + '">' + e.name + '</div>';
    gridHtml += '<div class="explorer-card-size">' + (e.is_dir ? 'Pasta' : formatBytes(e.size)) + '</div>';
    gridHtml += '<div class="explorer-card-actions" onclick="event.stopPropagation()">';
    if (!e.is_dir) {
      gridHtml += '<button onclick="previewFile(\\'' + e.path + '\\')" title="Ver / Editar"><i class="fa-solid fa-file-pen"></i></button>';
      gridHtml += '<button onclick="downloadFile(\\'' + e.path + '\\')" title="Descarregar"><i class="fa-solid fa-download"></i></button>';
    }
    gridHtml += '<button onclick="deleteItem(\\'' + e.path + '\\',' + e.is_dir + ')" title="Eliminar" style="background:#450a0a;color:#fecaca;"><i class="fa-solid fa-trash-can"></i></button>';
    gridHtml += '</div>';
    gridHtml += '</div>';
  });

  if (filtered.length === 0) {
    gridHtml = '<div style="grid-column:1/-1;text-align:center;padding:30px;color:var(--muted);"><i class="fa-solid fa-folder-open" style="font-size:2rem;margin-bottom:8px;display:block;"></i>Esta pasta está vazia</div>';
  }
  gridEl.innerHTML = gridHtml;

  // Render Lista
  const listEl = document.getElementById('listTbody');
  let listHtml = '';
  filtered.forEach(e => {
    listHtml += '<tr style="cursor:pointer;" onclick="onItemClick(\\'' + e.path + '\\',' + e.is_dir + ')">';
    listHtml += '<td><span style="margin-right:8px;">' + getFileIcon(e.name, e.is_dir) + '</span><strong>' + e.name + '</strong></td>';
    listHtml += '<td>' + (e.is_dir ? '--' : formatBytes(e.size)) + '</td>';
    listHtml += '<td>' + (e.is_dir ? 'Diretório' : 'Ficheiro') + '</td>';
    listHtml += '<td style="text-align:right;" onclick="event.stopPropagation()">';
    if (!e.is_dir) {
      listHtml += '<button onclick="previewFile(\\'' + e.path + '\\')" class="btn btn-secondary" style="padding:4px 8px;font-size:0.75rem;margin-right:4px;"><i class="fa-solid fa-file-pen"></i></button>';
      listHtml += '<button onclick="downloadFile(\\'' + e.path + '\\')" class="btn btn-secondary" style="padding:4px 8px;font-size:0.75rem;margin-right:4px;"><i class="fa-solid fa-download"></i></button>';
    }
    listHtml += '<button onclick="deleteItem(\\'' + e.path + '\\',' + e.is_dir + ')" class="btn btn-danger" style="padding:4px 8px;font-size:0.75rem;"><i class="fa-solid fa-trash-can"></i></button>';
    listHtml += '</td></tr>';
  });
  if (filtered.length === 0) {
    listHtml = '<tr><td colspan="4" style="text-align:center;padding:20px;color:var(--muted);">Esta pasta está vazia</td></tr>';
  }
  listEl.innerHTML = listHtml;
}

let currentViewingPath = '';

const BINARY_EXTENSIONS = [
  '.woff2', '.woff', '.ttf', '.otf', '.eot',
  '.png', '.jpg', '.jpeg', '.gif', '.ico', '.webp', '.bmp',
  '.bin', '.zip', '.tar', '.gz', '.pdf', '.mp3', '.wav'
];

function isBinaryFile(p) {
  const lower = p.toLowerCase();
  return BINARY_EXTENSIONS.some(ext => lower.endsWith(ext));
}

function onItemClick(path, isDir) {
  if (isDir) {
    changeDir(path);
  } else {
    previewFile(path);
  }
}

function previewFile(path) {
  currentViewingPath = path;
  document.getElementById('viewerPath').innerText = path;
  const fileName = path.split('/').pop();
  document.getElementById('viewerTitle').innerHTML = getFileIcon(fileName, false) + ' ' + fileName;

  const binaryBox = document.getElementById('binaryNotice');
  const txtArea = document.getElementById('viewerContent');
  const saveBtn = document.getElementById('viewerSaveBtn');

  if (isBinaryFile(path)) {
    binaryBox.style.display = 'block';
    document.getElementById('binaryName').innerText = fileName;
    document.getElementById('binaryIcon').innerHTML = getFileIcon(fileName, false);
    txtArea.style.display = 'none';
    saveBtn.style.display = 'none';
    document.getElementById('viewerModal').style.display = 'flex';
  } else {
    binaryBox.style.display = 'none';
    txtArea.style.display = 'block';
    saveBtn.style.display = 'inline-flex';
    txtArea.value = 'A carregar...';
    document.getElementById('viewerModal').style.display = 'flex';

    fetch('/api/sd/read?file=' + encodeURIComponent(path) + '&path=' + encodeURIComponent(path))
      .then(r => {
        if (!r.ok) throw new Error('HTTP ' + r.status);
        return r.text();
      })
      .then(content => {
        txtArea.value = content;
      })
      .catch(err => {
        txtArea.value = 'Erro ao ler ficheiro (' + err.message + ')';
        showToast('Erro ao ler ficheiro', true);
      });
  }
}

function downloadCurrentFile() {
  if (currentViewingPath) {
    downloadFile(currentViewingPath);
  }
}

function downloadFile(path) {
  const url = '/api/sd/download?file=' + encodeURIComponent(path) + '&path=' + encodeURIComponent(path);
  const a = document.createElement('a');
  a.href = url;
  a.download = path.split('/').pop();
  document.body.appendChild(a);
  a.click();
  document.body.removeChild(a);
}

function saveEditedFile() {
  const path = currentViewingPath || document.getElementById('viewerPath').innerText;
  const content = document.getElementById('viewerContent').value;
  showToast('A gravar ficheiro...');

  fetch('/api/sd/save', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ file: path, path: path, content: content })
  })
  .then(r => r.json())
  .then(res => {
    if (res.success) {
      showToast('Ficheiro guardado com sucesso!');
      closeModal('viewerModal');
      refreshDir();
    } else {
      showToast(res.msg || 'Erro ao gravar', true);
    }
  })
  .catch(() => showToast('Erro ao comunicar com o servidor', true));
}

function deleteItem(path, isDir) {
  const typeStr = isDir ? 'diretório e todo o seu conteúdo' : 'ficheiro';
  if (!confirm('Tem a certeza que deseja eliminar o ' + typeStr + ':\\n' + path + ' ?')) {
    return;
  }
  showToast('A eliminar...');

  fetch('/api/sd/delete', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ file: path, path: path, is_dir: isDir })
  })
  .then(r => r.json())
  .then(res => {
    if (res.success) {
      showToast('Eliminado com sucesso!');
      refreshDir();
    } else {
      showToast(res.msg || 'Erro ao eliminar', true);
    }
  })
  .catch(() => showToast('Erro ao comunicar com o servidor', true));
}

function openMkdirModal() {
  document.getElementById('mkdirCurrentPath').value = currentDir;
  document.getElementById('mkdirName').value = '';
  document.getElementById('mkdirModal').style.display = 'flex';
}

function submitMkdir(e) {
  e.preventDefault();
  const name = document.getElementById('mkdirName').value.trim();
  if (!name) return;
  const fullPath = (currentDir === '/' ? '' : currentDir) + '/' + name;

  fetch('/api/sd/mkdir', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ path: fullPath })
  })
  .then(r => r.json())
  .then(res => {
    if (res.success) {
      showToast('Pasta criada com sucesso!');
      closeModal('mkdirModal');
      refreshDir();
    } else {
      showToast(res.msg || 'Erro ao criar pasta', true);
    }
  });
}

function openUploadModal() {
  document.getElementById('uploadDestDir').value = currentDir;
  document.getElementById('uploadFileInput').value = '';
  document.getElementById('uploadProgressContainer').style.display = 'none';
  document.getElementById('uploadSubmitBtn').disabled = false;
  document.getElementById('uploadModal').style.display = 'flex';
}

function submitUpload(e) {
  e.preventDefault();
  const fileInput = document.getElementById('uploadFileInput');
  if (!fileInput.files || fileInput.files.length === 0) return;
  const file = fileInput.files[0];

  const pContainer = document.getElementById('uploadProgressContainer');
  const pBar = document.getElementById('uploadProgressBar');
  const pText = document.getElementById('uploadProgressText');
  const btn = document.getElementById('uploadSubmitBtn');

  pContainer.style.display = 'block';
  btn.disabled = true;

  const formData = new FormData();
  formData.append('file', file);

  const xhr = new XMLHttpRequest();
  const uploadUrl = '/api/sd/upload?dir=' + encodeURIComponent(currentDir);
  xhr.open('POST', uploadUrl, true);

  xhr.upload.onprogress = function(event) {
    if (event.lengthComputable) {
      const pct = Math.round((event.loaded / event.total) * 100);
      pBar.style.width = pct + '%';
      pText.innerText = 'A enviar: ' + pct + '% (' + formatBytes(event.loaded) + ' de ' + formatBytes(event.total) + ')';
    }
  };

  xhr.onload = function() {
    btn.disabled = false;
    if (xhr.status === 200) {
      showToast('Upload concluído com sucesso!');
      closeModal('uploadModal');
      refreshDir();
    } else {
      showToast('Erro no upload: ' + xhr.responseText, true);
    }
  };

  xhr.onerror = function() {
    btn.disabled = false;
    showToast('Falha na ligação durante o upload', true);
  };

  xhr.send(formData);
}

function closeModal(id) {
  document.getElementById(id).style.display = 'none';
}

document.addEventListener('DOMContentLoaded', () => {
  toggleView('grid');
  refreshDir();
});
</script>
"""

# ----------------------------------------------------------------------
# 4. PÁGINAS ESPECIALIZADAS DA BASE STATION (/www/base/)
# ----------------------------------------------------------------------

BASE_GPS_CONTENT = """
<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-satellite-dish"></i> Telemetria LoRa & Navegação da Frota</span>
    <div style="display:flex;align-items:center;gap:8px;">
      <label class="stat-label" style="margin:0;">Rover:</label>
      <select id="roverSelect" onchange="changeRover(this.value)" style="width:auto;margin:0;padding:6px 12px;background:#090e1a;color:var(--primary);font-weight:700;border:1px solid var(--primary);border-radius:8px;">
        <option value="1">Rover-1</option>
      </select>
    </div>
  </div>

  <div class="grid-4">
    <div class="stat-box">
      <div class="stat-label">Estado LoRa</div>
      <div class="stat-value" id="fixStatus" style="color:var(--red);">A ler...</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Velocidade</div>
      <div class="stat-value" id="speedVal" style="color:var(--primary);">0.0 kn</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Rumo Proa</div>
      <div class="stat-value" id="headingVal">0°</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Sinal Rádio</div>
      <div class="stat-value" id="rssiVal" style="color:var(--green);">0 dBm</div>
    </div>
  </div>

  <div class="grid-2" style="margin-top:16px;">
    <div class="stat-box">
      <div class="stat-label">Latitude (WGS84)</div>
      <div class="stat-value" id="latVal" style="font-size:1.6rem;color:var(--primary);">0.000000</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Longitude (WGS84)</div>
      <div class="stat-value" id="lngVal" style="font-size:1.6rem;color:var(--primary);">0.000000</div>
    </div>
  </div>

  <div style="margin-top:20px;" class="btn-group">
    <a id="osmLink" href="https://www.openstreetmap.org" target="_blank" class="btn btn-primary">
      <i class="fa-solid fa-map"></i> Ver no OpenStreetMap
    </a>
    <a id="mapsLink" href="https://maps.google.com" target="_blank" class="btn btn-secondary">
      <i class="fa-solid fa-location-dot"></i> Google Maps
    </a>
  </div>
</div>

<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-ship"></i> Visão Geral da Frota de Rovers</span>
  </div>
  <div style="overflow-x:auto;">
    <table>
      <thead>
        <tr>
          <th>ID / Código</th>
          <th>Estado</th>
          <th>Coordenadas</th>
          <th>Velocidade</th>
          <th>Bateria</th>
          <th>Sinal LoRa</th>
          <th>Ação</th>
        </tr>
      </thead>
      <tbody id="fleetTableBody">
        <tr><td colspan="7" style="text-align:center;color:var(--muted);">A carregar telemetria da frota...</td></tr>
      </tbody>
    </table>
  </div>
</div>

<script>
function changeRover(id) {
  fetch('/api/select_rover', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({rover_id: parseInt(id)})
  }).then(() => refreshData());
}

function refreshData() {
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      const sel = data.selected;
      if (sel) {
        document.getElementById('latVal').innerText = (sel.lat || 0).toFixed(6);
        document.getElementById('lngVal').innerText = (sel.lng || 0).toFixed(6);
        document.getElementById('speedVal').innerText = (sel.speed_knots || 0).toFixed(1) + ' kn';
        document.getElementById('headingVal').innerText = (sel.heading_deg || 0).toFixed(0) + '°';
        document.getElementById('rssiVal').innerText = (sel.rssi || 0) + ' dBm';
        
        const st = document.getElementById('fixStatus');
        if (sel.is_online) {
          st.innerText = 'ONLINE';
          st.style.color = 'var(--green)';
        } else if (data.lora_ready) {
          st.innerText = 'RÁDIO OK (ESCUTA)';
          st.style.color = 'var(--primary)';
        } else if (data.lora_enabled) {
          st.innerText = 'FALHA RÁDIO';
          st.style.color = 'var(--red)';
        } else {
          st.innerText = 'REPOUSO';
          st.style.color = 'var(--muted)';
        }

        document.getElementById('mapsLink').href = 'https://maps.google.com/?q=' + sel.lat + ',' + sel.lng;
        document.getElementById('osmLink').href = 'https://www.openstreetmap.org/?mlat=' + sel.lat + '&mlon=' + sel.lng + '#map=17/' + sel.lat + '/' + sel.lng;
      }

      if (data.rovers && data.rovers.length) {
        let optionsHtml = '';
        let rowsHtml = '';
        data.rovers.forEach(rov => {
          const isSelected = sel && (sel.id === rov.id);
          optionsHtml += `<option value="${rov.id}" ${isSelected ? 'selected' : ''}>${rov.code} ${rov.is_online ? '[ONLINE]' : '[OFFLINE]'}</option>`;
          
          rowsHtml += `<tr>
            <td><strong>${rov.code}</strong></td>
            <td><span class="badge" style="background:${rov.is_online ? '#065f46' : '#7f1d1d'};color:${rov.is_online ? '#6ee7b7' : '#fca5a5'};">${rov.is_online ? 'ONLINE' : 'OFFLINE'}</span></td>
            <td>${(rov.lat || 0).toFixed(4)}, ${(rov.lng || 0).toFixed(4)}</td>
            <td>${(rov.speed_knots || 0).toFixed(1)} kn</td>
            <td><strong style="color:${rov.battery_pct < 25 ? 'var(--red)' : 'var(--green)'};">${rov.battery_pct || 0}%</strong> (${(rov.battery_voltage || 0).toFixed(1)}V)</td>
            <td>${rov.rssi || 0} dBm</td>
            <td><button onclick="changeRover(${rov.id})" class="btn ${isSelected ? 'btn-secondary' : 'btn-primary'}" style="padding:4px 10px;font-size:0.75rem;">${isSelected ? 'Selecionado' : 'Selecionar'}</button></td>
          </tr>`;
        });
        document.getElementById('roverSelect').innerHTML = optionsHtml;
        document.getElementById('fleetTableBody').innerHTML = rowsHtml;
      }
    }).catch(() => {});
}

setInterval(refreshData, 1500);
document.addEventListener('DOMContentLoaded', refreshData);
</script>
"""

BASE_BATTERY_CONTENT = """
<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-battery-full"></i> Telemetria de Bateria LiPo 4S da Frota</span>
    <div style="display:flex;align-items:center;gap:8px;">
      <label class="stat-label" style="margin:0;">Rover:</label>
      <select id="roverSelect" onchange="changeRover(this.value)" style="width:auto;margin:0;padding:6px 12px;background:#090e1a;color:var(--primary);font-weight:700;border:1px solid var(--primary);border-radius:8px;">
        <option value="1">Rover-1</option>
      </select>
    </div>
  </div>

  <div style="text-align:center;padding:20px 0;">
    <div id="batPct" style="font-size:3.5rem;font-weight:800;color:var(--green);">0%</div>
    <div class="progress-bg" style="max-width:400px;margin:0 auto;">
      <div id="batBar" class="progress-bar" style="width:0%;background:var(--green);"></div>
    </div>
  </div>

  <div class="grid-4">
    <div class="stat-box">
      <div class="stat-label">Tensão Total (Pack)</div>
      <div class="stat-value" id="vTotVal">0.00 V</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Média por Célula</div>
      <div class="stat-value" id="vCellVal" style="color:var(--primary);">0.00 V/cel</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Química do Pack</div>
      <div class="stat-value">LiPo 4S</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Estado Pack</div>
      <div class="stat-value" id="batHealth" style="color:var(--green);">NORMAL</div>
    </div>
  </div>

  <div style="margin-top:20px;">
    <div class="stat-label" style="margin-bottom:8px;">Distribuição Estimada de Tensão por Célula (LiPo 4S):</div>
    <div class="grid-4">
      <div class="stat-box" style="text-align:center;">
        <div class="stat-label">Célula 1</div>
        <div class="stat-value cell-v" style="font-size:1.2rem;color:var(--primary);">0.00 V</div>
      </div>
      <div class="stat-box" style="text-align:center;">
        <div class="stat-label">Célula 2</div>
        <div class="stat-value cell-v" style="font-size:1.2rem;color:var(--primary);">0.00 V</div>
      </div>
      <div class="stat-box" style="text-align:center;">
        <div class="stat-label">Célula 3</div>
        <div class="stat-value cell-v" style="font-size:1.2rem;color:var(--primary);">0.00 V</div>
      </div>
      <div class="stat-box" style="text-align:center;">
        <div class="stat-label">Célula 4</div>
        <div class="stat-value cell-v" style="font-size:1.2rem;color:var(--primary);">0.00 V</div>
      </div>
    </div>
  </div>
</div>

<script>
function changeRover(id) {
  fetch('/api/select_rover', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({rover_id: parseInt(id)})
  }).then(() => refreshData());
}

function refreshData() {
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      const sel = data.selected;
      if (!sel) return;
      const p = sel.battery_pct || 0;
      const v = sel.battery_voltage || 0;
      const vc = (v / 4.0);
      const col = p < 25 ? 'var(--red)' : (p < 50 ? 'var(--yellow)' : 'var(--green)');

      document.getElementById('batPct').innerText = p + '%';
      document.getElementById('batPct').style.color = col;
      document.getElementById('batBar').style.width = p + '%';
      document.getElementById('batBar').style.background = col;
      document.getElementById('vTotVal').innerText = v.toFixed(2) + ' V';
      document.getElementById('vCellVal').innerText = vc.toFixed(2) + ' V/cel';
      document.querySelectorAll('.cell-v').forEach(el => el.innerText = vc.toFixed(2) + ' V');

      const h = document.getElementById('batHealth');
      h.innerText = p < 20 ? 'CRÍTICO' : (p < 40 ? 'BAIXA' : 'NORMAL');
      h.style.color = col;

      if (data.rovers && data.rovers.length) {
        let opt = '';
        data.rovers.forEach(rov => {
          opt += `<option value="${rov.id}" ${sel.id === rov.id ? 'selected' : ''}>${rov.code} (${rov.battery_pct}%)</option>`;
        });
        document.getElementById('roverSelect').innerHTML = opt;
      }
    }).catch(() => {});
}

setInterval(refreshData, 1500);
document.addEventListener('DOMContentLoaded', refreshData);
</script>
"""

BASE_CONTROL_CONTENT = """
<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-gamepad"></i> Centro de Comando Remoto da Frota</span>
    <div style="display:flex;align-items:center;gap:8px;">
      <label class="stat-label" style="margin:0;">Rover Alvo:</label>
      <select id="targetRoverSelect" onchange="changeRover(this.value)" style="width:auto;margin:0;padding:6px 12px;background:#090e1a;color:var(--primary);font-weight:700;border:1px solid var(--primary);border-radius:8px;">
        <option value="1">Rover-1</option>
      </select>
    </div>
  </div>

  <div class="grid-4">
    <div class="stat-box">
      <div class="stat-label">Modo Motor</div>
      <div class="stat-value" id="curMotor" style="color:var(--yellow);font-size:1.1rem;">idle</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Estado Âncora</div>
      <div class="stat-value" id="curAnchor" style="color:var(--primary);font-size:1.1rem;">retracted</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Profundidade</div>
      <div class="stat-value" id="curDepth">0.0 m</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Sinal Rádio</div>
      <div class="stat-value" id="curRssi" style="color:var(--green);">0 dBm</div>
    </div>
  </div>
</div>

<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-fan"></i> Propulsão ESC & Leme de Direção</span>
  </div>
  <div class="grid-2">
    <div>
      <div class="stat-label">Aceleração ESC: <span id="thrVal" style="font-size:1.1rem;color:var(--primary);">0%</span></div>
      <input type="range" id="throttleSlider" min="-100" max="100" value="0" class="slider" oninput="updateSliders()" onchange="sendActuators()">
      <div class="btn-group" style="margin-top:12px;">
        <button onclick="setThrottle(0)" class="btn btn-secondary">0% (Stop)</button>
        <button onclick="setThrottle(25)" class="btn btn-secondary">+25%</button>
        <button onclick="setThrottle(50)" class="btn btn-secondary">+50%</button>
        <button onclick="setThrottle(100)" class="btn btn-primary">+100%</button>
        <button onclick="setThrottle(-50)" class="btn btn-secondary">-50% (Ré)</button>
      </div>
    </div>

    <div>
      <div class="stat-label">Ângulo do Leme: <span id="rudVal" style="font-size:1.1rem;color:var(--primary);">0%</span></div>
      <input type="range" id="rudderSlider" min="-100" max="100" value="0" class="slider" oninput="updateSliders()" onchange="sendActuators()">
      <div class="btn-group" style="margin-top:12px;">
        <button onclick="setRudder(-75)" class="btn btn-secondary">⬅ Bombordo (-75%)</button>
        <button onclick="setRudder(0)" class="btn btn-secondary">Centro (0%)</button>
        <button onclick="setRudder(75)" class="btn btn-secondary">Estibordo (+75%) ➡</button>
      </div>
    </div>
  </div>
</div>

<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-anchor"></i> Guincho da Âncora & Travão</span>
  </div>
  <div class="btn-group">
    <button onclick="sendAction(3)" class="btn btn-primary"><i class="fa-solid fa-arrow-down"></i> Lançar Âncora (Auto-Trancar)</button>
    <button onclick="sendAction(17)" class="btn btn-secondary" style="background:#d97706;color:#fff;"><i class="fa-solid fa-lock-open"></i> Libertar (Sem Sensor)</button>
    <button onclick="sendAction(16)" class="btn btn-primary" style="background:#059669;color:#fff;"><i class="fa-solid fa-lock"></i> Trancar</button>
    <button onclick="sendAction(4)" class="btn btn-primary"><i class="fa-solid fa-arrow-up"></i> Recolher Âncora (Guincho)</button>
    <button onclick="sendAction(5)" class="btn btn-secondary"><i class="fa-solid fa-stop"></i> Parar Guincho</button>
  </div>
</div>

<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-compass"></i> Modos de Navegação & Segurança</span>
  </div>
  <div class="btn-group">
    <button onclick="sendAction(1)" class="btn" style="background:#0284c7;color:#fff;"><i class="fa-solid fa-location-crosshairs"></i> Hold Station (GPS)</button>
    <button onclick="sendAction(7)" class="btn" style="background:#7c3aed;color:#fff;"><i class="fa-solid fa-house"></i> Return to Launch (RTL)</button>
    <button onclick="sendAction(10)" class="btn btn-secondary"><i class="fa-solid fa-gamepad"></i> Modo Manual</button>
    <button onclick="sendAction(8)" class="btn" style="background:var(--yellow);color:#0f172a;"><i class="fa-solid fa-bell"></i> Alarme Sonoro / Strobe</button>
    <button onclick="sendEmergencyStop()" class="btn btn-danger" style="font-size:1rem;padding:12px 24px;"><i class="fa-solid fa-ban"></i> PARAGEM DE EMERGÊNCIA</button>
  </div>
</div>

<script>
function updateSliders() {
  document.getElementById('thrVal').innerText = document.getElementById('throttleSlider').value + '%';
  document.getElementById('rudVal').innerText = document.getElementById('rudderSlider').value + '%';
}

function setThrottle(v) {
  document.getElementById('throttleSlider').value = v;
  updateSliders();
  sendActuators();
}

function setRudder(v) {
  document.getElementById('rudderSlider').value = v;
  updateSliders();
  sendActuators();
}

function sendActuators() {
  const t = parseInt(document.getElementById('throttleSlider').value);
  const r = parseInt(document.getElementById('rudderSlider').value);
  fetch('/api/control/actuator', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({throttle: t, rudder: r})
  });
}

function sendAction(a) {
  const rid = parseInt(document.getElementById('targetRoverSelect').value);
  fetch('/api/control/action', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({action: a, rover_id: rid})
  }).then(r => r.json()).then(res => {
    showToast(res.msg || 'Comando enviado');
  });
}

function sendEmergencyStop() {
  const thr = document.getElementById('throttleSlider');
  const rud = document.getElementById('rudderSlider');
  if (thr) thr.value = 0;
  if (rud) rud.value = 0;
  const tv = document.getElementById('thrVal');
  const rv = document.getElementById('rudVal');
  if (tv) tv.innerText = '0%';
  if (rv) rv.innerText = '0%';
  sendAction(2);
}

function changeRover(id) {
  fetch('/api/select_rover', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({rover_id: parseInt(id)})
  }).then(() => refreshData());
}

function refreshData() {
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      const sel = data.selected;
      if (sel) {
        document.getElementById('curMotor').innerText = sel.motor_status !== undefined ? sel.motor_status : 'idle';
        document.getElementById('curAnchor').innerText = sel.anchor_status !== undefined ? sel.anchor_status : 'retracted';
        document.getElementById('curDepth').innerText = (sel.anchor_depth_m || 0).toFixed(1) + ' m';
        document.getElementById('curRssi').innerText = (sel.rssi || 0) + ' dBm';
      }
      if (data.rovers && data.rovers.length) {
        let opt = '';
        data.rovers.forEach(rov => {
          opt += `<option value="${rov.id}" ${sel && sel.id === rov.id ? 'selected' : ''}>${rov.code}</option>`;
        });
        document.getElementById('targetRoverSelect').innerHTML = opt;
      }
    }).catch(() => {});
}

setInterval(refreshData, 1500);
document.addEventListener('DOMContentLoaded', refreshData);
</script>
"""

BASE_WIFI_CARD = """
<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-fingerprint"></i> Identificação Única da Base (Portal Cloud)</span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Este endereço MAC de hardware é o identificador único e exclusivo desta Base Station utilizado nas comunicações com o portal WindDragons (<span style="color:var(--primary);">https://winddragons.app</span>).
  </p>
  <div class="grid-2">
    <div class="stat-box">
      <div class="stat-label">Endereço MAC de Hardware (Station ID)</div>
      <div class="stat-value" id="baseMacVal" style="color:var(--primary);font-family:monospace;font-size:1.3rem;">--:--:--:--:--:--</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Nome da Estação Base</div>
      <div class="stat-value" id="baseStationName" style="color:var(--yellow);font-size:1.3rem;">BASE-ALCOCHETE-01</div>
    </div>
  </div>
</div>
"""

CONSOLE_CARD_TEMPLATE = """
<!-- Consola de Sistema & Monitor Série em Tempo Real -->
<div class="card" id="consoleCard" style="margin-top:24px;">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
    <span><i class="fa-solid fa-terminal" style="color:var(--primary);"></i> __CONSOLE_TITLE__</span>
    <div style="display:flex;align-items:center;gap:12px;">
      <span id="consoleStatusBadge" class="badge" style="background:#334155;color:#94a3b8;font-size:0.75rem;padding:4px 10px;">PAUSADO</span>
      <label class="switch" title="Ativar/Desativar streaming em tempo real">
        <input type="checkbox" id="consoleToggle" onchange="toggleConsoleStreaming(this.checked)">
        <span class="slider-toggle"></span>
      </label>
    </div>
  </div>

  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
    Monitorização em tempo real das mensagens de sistema __CONSOLE_DEVICE__, tráfego UART inter-ESP com o Coprocessador C6 e rádio LoRa.
    Ative o interruptor para ligar o streaming de logs.
  </p>

  <div style="display:flex;gap:8px;margin-bottom:10px;flex-wrap:wrap;align-items:center;">
    <div style="flex:1;min-width:200px;">
      <input type="text" id="consoleFilter" placeholder="Filtrar por texto (ex: C6, TELEM, LORA, HTTP)..." oninput="applyConsoleFilter()" style="width:100%;padding:6px 12px;font-size:0.82rem;background:#090d16;border:1px solid rgba(255,255,255,0.1);border-radius:6px;color:#f1f5f9;">
    </div>
    <button type="button" onclick="clearConsoleLog()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-trash-can"></i> Limpar
    </button>
    <button type="button" id="consoleScrollBtn" onclick="toggleConsoleScroll()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;background:rgba(6,182,212,0.15);color:var(--primary);border-color:rgba(6,182,212,0.3);">
      <i class="fa-solid fa-arrows-down-to-line"></i> Auto-Scroll: ON
    </button>
    <button type="button" onclick="copyConsoleLog()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-copy"></i> Copiar
    </button>
  </div>

  <div id="consoleTerminalWindow" style="height:320px;background:#070a12;border:1px solid rgba(255,255,255,0.08);border-radius:8px;padding:12px;overflow-y:auto;font-family:ui-monospace,SFMono-Regular,Menlo,Monaco,Consolas,'Liberation Mono','Courier New',monospace;font-size:0.82rem;line-height:1.5;color:#e2e8f0;white-space:pre-wrap;word-break:break-all;">
    <div id="consolePlaceholder" style="color:#64748b;font-style:italic;">Consola inativa. Ligue o interruptor no canto superior direito para receber logs em direto...</div>
  </div>

  <div style="display:flex;gap:8px;margin-top:10px;">
    <input type="text" id="consoleCmdInput" placeholder="Comando UART para o C6 (ex: __CONSOLE_CMD__, CMD:GET_VER, CMD:STATUS, CLEAR)..." onkeydown="if(event.key==='Enter'){event.preventDefault();sendConsoleCmd();}" style="flex:1;padding:8px 12px;background:#090d16;border:1px solid rgba(255,255,255,0.12);border-radius:6px;color:#38bdf8;font-family:monospace;font-size:0.85rem;">
    <button type="button" onclick="sendConsoleCmd()" class="btn btn-primary" style="padding:8px 18px;font-size:0.85rem;">
      <i class="fa-solid fa-paper-plane"></i> Enviar
    </button>
  </div>
</div>

<script>
let consoleStreaming = false;
let consoleTimer = null;
let consoleLastId = 0;
let consoleLines = [];
let consoleAutoScroll = true;

function toggleConsoleStreaming(active) {
  consoleStreaming = active;
  const badge = document.getElementById('consoleStatusBadge');
  const placeholder = document.getElementById('consolePlaceholder');

  if (active) {
    if (badge) {
      badge.textContent = 'ONLINE (1s)';
      badge.style.background = '#065f46';
      badge.style.color = '#34d399';
    }
    if (placeholder) placeholder.style.display = 'none';
    fetchConsoleLogs();
    if (!consoleTimer) {
      consoleTimer = setInterval(fetchConsoleLogs, 1000);
    }
  } else {
    if (badge) {
      badge.textContent = 'PAUSADO';
      badge.style.background = '#334155';
      badge.style.color = '#94a3b8';
    }
    if (consoleTimer) {
      clearInterval(consoleTimer);
      consoleTimer = null;
    }
  }
}

function fetchConsoleLogs() {
  if (window.otaInProgress) return;
  fetch('/api/console?since=' + consoleLastId)
    .then(r => r.json())
    .then(data => {
      if (!data) return;
      if (data.last_id !== undefined) {
        consoleLastId = data.last_id;
      }
      if (data.lines && data.lines.length > 0) {
        data.lines.forEach(l => {
          consoleLines.push(l);
        });
        if (consoleLines.length > 500) {
          consoleLines = consoleLines.slice(consoleLines.length - 500);
        }
        renderConsoleTerminal();
      }
    })
    .catch(err => {
      console.warn('Erro consola:', err);
    });
}

function renderConsoleTerminal() {
  const term = document.getElementById('consoleTerminalWindow');
  if (!term) return;
  const filter = (document.getElementById('consoleFilter')?.value || '').toLowerCase().trim();

  let filtered = consoleLines;
  if (filter) {
    filtered = consoleLines.filter(l => (l.msg || '').toLowerCase().includes(filter));
  }

  if (filtered.length === 0) {
    term.innerHTML = '<div style="color:#64748b;font-style:italic;">' + (filter ? 'Nenhum registo corresponde ao filtro.' : 'A aguardar mensagens...') + '</div>';
    return;
  }

  let html = '';
  filtered.forEach(l => {
    let msg = escapeConsoleHtml(l.msg || '');
    let color = '#e2e8f0';
    if (msg.includes('<<<') || msg.includes('TELEM:')) color = '#34d399';
    else if (msg.includes('>>>') || msg.includes('TX')) color = '#38bdf8';
    else if (msg.includes('ERRO') || msg.includes('ERROR') || msg.includes('FAIL')) color = '#f87171';
    else if (msg.includes('★') || msg.includes('PONG:VER')) color = '#fbbf24';
    else if (msg.includes('[C6]')) color = '#c084fc';
    else if (msg.includes('[HTTP]') || msg.includes('[WIFI]')) color = '#67e8f9';

    const sec = (l.ms / 1000).toFixed(2);
    html += '<div style="margin-bottom:2px;color:' + color + ';">' +
      '<span style="color:#64748b;user-select:none;margin-right:8px;">[' + sec + 's]</span>' +
      msg +
      '</div>';
  });

  term.innerHTML = html;
  if (consoleAutoScroll) {
    term.scrollTop = term.scrollHeight;
  }
}

function applyConsoleFilter() {
  renderConsoleTerminal();
}

function toggleConsoleScroll() {
  consoleAutoScroll = !consoleAutoScroll;
  const btn = document.getElementById('consoleScrollBtn');
  if (btn) {
    if (consoleAutoScroll) {
      btn.innerHTML = '<i class="fa-solid fa-arrows-down-to-line"></i> Auto-Scroll: ON';
      btn.style.background = 'rgba(6,182,212,0.15)';
      btn.style.color = 'var(--primary)';
      btn.style.borderColor = 'rgba(6,182,212,0.3)';
      const term = document.getElementById('consoleTerminalWindow');
      if (term) term.scrollTop = term.scrollHeight;
    } else {
      btn.innerHTML = '<i class="fa-solid fa-arrows-down-to-line"></i> Auto-Scroll: OFF';
      btn.style.background = 'var(--btn-secondary-bg)';
      btn.style.color = 'var(--muted)';
      btn.style.borderColor = 'transparent';
    }
  }
}

function clearConsoleLog() {
  consoleLines = [];
  fetch('/api/console/clear', { method: 'POST' }).catch(() => {});
  const term = document.getElementById('consoleTerminalWindow');
  if (term) {
    term.innerHTML = '<div style="color:#64748b;font-style:italic;">Consola limpa.</div>';
  }
}

function copyConsoleLog() {
  const text = consoleLines.map(l => '[' + (l.ms/1000).toFixed(2) + 's] ' + (l.msg || '')).join('\\n');
  if (navigator.clipboard && window.isSecureContext) {
    navigator.clipboard.writeText(text).then(() => showToast('Logs copiados para a área de transferência!'));
  } else {
    const ta = document.createElement('textarea');
    ta.value = text;
    document.body.appendChild(ta);
    ta.select();
    document.execCommand('copy');
    document.body.removeChild(ta);
    showToast('Logs copiados!');
  }
}

function sendConsoleCmd() {
  const input = document.getElementById('consoleCmdInput');
  if (!input) return;
  const cmd = input.value.trim();
  if (!cmd) return;

  input.value = '';
  consoleLines.push({ id: 0, ms: Date.now() % 1000000, msg: '>>> [WEB TX] ' + cmd });
  renderConsoleTerminal();

  fetch('/api/console/send', {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body: 'cmd=' + encodeURIComponent(cmd)
  })
  .then(r => r.json())
  .then(res => {
    if (res.status === 'ok') {
      showToast('Comando enviado: ' + cmd);
      if (!consoleStreaming) {
        setTimeout(fetchConsoleLogs, 300);
      }
    } else {
      showToast('Erro ao enviar: ' + (res.msg || 'Falha'), true);
    }
  })
  .catch(err => {
    showToast('Erro de rede ao enviar comando', true);
  });
}

function escapeConsoleHtml(s) {
  return s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}
</script>
"""

BASE_CONSOLE_CARD = CONSOLE_CARD_TEMPLATE.replace(
    "__CONSOLE_TITLE__", "Consola de Sistema & Monitor Série (Estação Base)"
).replace(
    "__CONSOLE_DEVICE__", "da Estação Base"
).replace(
    "__CONSOLE_CMD__", "PING"
)

ROVER_CONSOLE_CARD = CONSOLE_CARD_TEMPLATE.replace(
    "__CONSOLE_TITLE__", "Consola de Sistema & Monitor Série (Rover)"
).replace(
    "__CONSOLE_DEVICE__", "do Rover"
).replace(
    "__CONSOLE_CMD__", "CMD:JOY:0:0"
)

BASE_LORA_CARD = """
<div class="card" id="baseLoraCard">
  <div class="card-title">
    <span><i class="fa-solid fa-tower-broadcast"></i> Diagnóstico e Comunicações LoRa (433 MHz)</span>
    <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
      <span id="baseLoraHwBadge" class="badge" style="background:#064e3b;color:#a7f3d0;border:1px solid #059669;">
        <i class="fa-solid fa-circle-check"></i> SX1278 ONLINE
      </span>
      <span id="baseLoraPollBadge" class="badge" style="background:#1e3a8a;color:#93c5fd;border:1px solid #3b82f6;">
        <i class="fa-solid fa-arrows-rotate fa-spin"></i> A FAZER POLLING (1 Hz)
      </span>
    </div>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Monitorização em tempo real do rádio SX1278 no Coprocessador C6 via barramento FSPI e ciclo de polling contínuo aos rovers no canal 433.0 MHz.
  </p>

  <div class="grid-4" style="margin-bottom:16px;">
    <div class="stat-box">
      <div class="stat-label">Polls Enviados (TX)</div>
      <div class="stat-value" id="baseLoraTxPolls" style="color:var(--primary);">0</div>
      <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Transmissões de pedido</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Telemetrias Recebidas (RX)</div>
      <div class="stat-value" id="baseLoraRxTelems" style="color:var(--green);">0</div>
      <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Respostas dos Rovers</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Última Resposta</div>
      <div class="stat-value" id="baseLoraLastRxAgo" style="color:var(--yellow);font-size:1.15rem;">Nunca</div>
      <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;" id="baseLoraLastRxSub">A aguardar sinal do Rover...</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Sinal LoRa (RSSI / SNR)</div>
      <div class="stat-value" id="baseLoraSignal" style="font-size:1.15rem;">-- dBm / -- dB</div>
      <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Último pacote recebido</div>
    </div>
  </div>

  <div style="background:rgba(0,0,0,0.2);padding:14px 18px;border-radius:10px;border:1px solid var(--card-border);display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:12px;">
    <div style="font-size:0.8rem;color:var(--muted);">
      <strong style="color:var(--text);"><i class="fa-solid fa-sliders"></i> Configuração RF:</strong> 
      433.0 MHz &bull; BW 250 kHz &bull; SF7 &bull; CR 4/5 &bull; Sync 0x12 &bull; Potência 17 dBm
    </div>
    <div style="display:flex;align-items:center;gap:10px;">
      <button type="button" onclick="triggerBaseLoraPoll()" class="btn btn-primary" id="btnForcePoll">
        <i class="fa-solid fa-paper-plane"></i> Forçar Poll / Ping Imediato
      </button>
      <span id="basePollFeedback" style="font-size:0.8rem;color:var(--green);"></span>
    </div>
  </div>
</div>

<script>
function refreshBaseLoraStatus() {
  if (window.otaInProgress) return;
  fetch('/api/lora/status')
    .then(r => r.json())
    .then(d => {
      const elHw = document.getElementById('baseLoraHwBadge');
      if (elHw) {
        if (d.hw_ready) {
          elHw.innerHTML = '<i class=\"fa-solid fa-circle-check\"></i> SX1278 ONLINE';
          elHw.style.background = '#064e3b';
          elHw.style.color = '#a7f3d0';
          elHw.style.borderColor = '#059669';
        } else {
          elHw.innerHTML = '<i class=\"fa-solid fa-triangle-exclamation\"></i> ERRO RF / DESCONECTADO';
          elHw.style.background = '#7f1d1d';
          elHw.style.color = '#fecaca';
          elHw.style.borderColor = '#dc2626';
        }
      }

      const elPoll = document.getElementById('baseLoraPollBadge');
      if (elPoll) {
        if (d.is_polling) {
          elPoll.innerHTML = '<i class=\"fa-solid fa-arrows-rotate fa-spin\"></i> A FAZER POLLING (1 Hz)';
          elPoll.style.background = '#1e3a8a';
          elPoll.style.color = '#93c5fd';
          elPoll.style.borderColor = '#3b82f6';
        } else {
          elPoll.innerHTML = '<i class=\"fa-solid fa-pause\"></i> POLLING PARADO';
          elPoll.style.background = '#334155';
          elPoll.style.color = '#cbd5e1';
          elPoll.style.borderColor = '#475569';
        }
      }

      const elTx = document.getElementById('baseLoraTxPolls');
      if (elTx) elTx.innerText = d.tx_polls || 0;

      const elRx = document.getElementById('baseLoraRxTelems');
      if (elRx) elRx.innerText = d.rx_telemetry || 0;

      const elAgo = document.getElementById('baseLoraLastRxAgo');
      const elSub = document.getElementById('baseLoraLastRxSub');
      if (elAgo) {
        const ago = d.last_comm_seconds_ago;
        if (ago === undefined || ago === null || ago >= 900000 || ago === 999999) {
          elAgo.innerText = 'Nunca';
          elAgo.style.color = 'var(--yellow)';
          if (elSub) elSub.innerText = 'A aguardar resposta do Rover...';
        } else if (ago <= 3) {
          elAgo.innerText = ago + 's atrás';
          elAgo.style.color = 'var(--green)';
          if (elSub) elSub.innerText = 'Ligação LoRa bidirecional ativa';
        } else if (ago < 10) {
          elAgo.innerText = ago + 's atrás';
          elAgo.style.color = 'var(--yellow)';
          if (elSub) elSub.innerText = 'Sinal recente';
        } else {
          elAgo.innerText = ago + 's atrás';
          elAgo.style.color = 'var(--red)';
          if (elSub) elSub.innerText = 'Sem contacto (>10s)';
        }
      }

      const elSig = document.getElementById('baseLoraSignal');
      if (elSig) {
        if (d.rx_telemetry > 0 && d.rssi !== 0) {
          elSig.innerText = d.rssi.toFixed(1) + ' dBm / ' + (d.snr ? d.snr.toFixed(1) : '0.0') + ' dB';
          elSig.style.color = d.rssi > -95 ? 'var(--green)' : 'var(--yellow)';
        } else {
          elSig.innerText = '-- dBm / -- dB';
          elSig.style.color = 'var(--muted)';
        }
      }
    })
    .catch(() => {});
}

function triggerBaseLoraPoll() {
  const btn = document.getElementById('btnForcePoll');
  const fb = document.getElementById('basePollFeedback');
  if (btn) btn.disabled = true;
  if (fb) fb.innerText = 'A transmitir...';

  fetch('/api/lora/poll', { method: 'POST' })
    .then(r => r.json())
    .then(d => {
      if (fb) fb.innerText = 'Poll enviado!';
      setTimeout(() => {
        refreshBaseLoraStatus();
        if (fb) fb.innerText = '';
        if (btn) btn.disabled = false;
      }, 1000);
    })
    .catch(e => {
      if (fb) fb.innerText = 'Erro ao enviar';
      if (btn) btn.disabled = false;
    });
}

setInterval(refreshBaseLoraStatus, 1500);
setTimeout(refreshBaseLoraStatus, 300);
</script>
"""

ROVER_LORA_CARD = """
<div class="card" id="roverLoraCard">
  <div class="card-title">
    <span><i class="fa-solid fa-tower-broadcast"></i> Diagnóstico e Comunicações LoRa (433 MHz)</span>
    <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
      <span id="roverLoraHwBadge" class="badge" style="background:#064e3b;color:#a7f3d0;border:1px solid #059669;">
        <i class="fa-solid fa-circle-check"></i> SX1278 ONLINE
      </span>
      <span id="roverLoraContactBadge" class="badge" style="background:#78350f;color:#fde68a;border:1px solid #b45309;">
        <i class="fa-solid fa-clock"></i> A AGUARDAR BASE
      </span>
    </div>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Estado do rádio SX1278 no Coprocessador C6 via barramento FSPI e monitorização de pedidos/polls recebidos da Estação Base.
  </p>

  <div class="grid-4" style="margin-bottom:16px;">
    <div class="stat-box">
      <div class="stat-label">Pedidos da Base (RX)</div>
      <div class="stat-value" id="roverLoraRxPolls" style="color:var(--primary);">0</div>
      <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Polls e comandos recebidos</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Telemetrias Enviadas (TX)</div>
      <div class="stat-value" id="roverLoraTxTelems" style="color:var(--green);">0</div>
      <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Pacotes 433MHz transmitidos</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Último Pedido Recebido</div>
      <div class="stat-value" id="roverLoraLastRxAgo" style="color:var(--yellow);font-size:1.15rem;">Nunca</div>
      <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;" id="roverLoraLastRxSub">Aguardando sinal da Base...</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Sinal da Base (RSSI / SNR)</div>
      <div class="stat-value" id="roverLoraSignal" style="font-size:1.15rem;">-- dBm / -- dB</div>
      <div style="font-size:0.72rem;color:var(--muted);margin-top:2px;">Última receção pelo ar</div>
    </div>
  </div>

  <div style="background:rgba(0,0,0,0.2);padding:14px 18px;border-radius:10px;border:1px solid var(--card-border);display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:12px;">
    <div style="font-size:0.8rem;color:var(--muted);">
      <strong style="color:var(--text);"><i class="fa-solid fa-sliders"></i> Configuração RF:</strong> 
      433.0 MHz &bull; BW 250 kHz &bull; SF7 &bull; CR 4/5 &bull; Sync 0x12 &bull; Potência 17 dBm
    </div>
    <div style="display:flex;align-items:center;gap:10px;">
      <button type="button" onclick="triggerRoverLoraTelem()" class="btn btn-primary" id="btnForceTelem">
        <i class="fa-solid fa-paper-plane"></i> Transmitir Telemetria Agora
      </button>
      <span id="roverTelemFeedback" style="font-size:0.8rem;color:var(--green);"></span>
    </div>
  </div>
</div>

<script>
function refreshRoverLoraStatus() {
  if (window.otaInProgress) return;
  fetch('/api/lora/status')
    .then(r => r.json())
    .then(d => {
      const elHw = document.getElementById('roverLoraHwBadge');
      if (elHw) {
        if (d.hw_ready) {
          elHw.innerHTML = '<i class=\"fa-solid fa-circle-check\"></i> SX1278 ONLINE';
          elHw.style.background = '#064e3b';
          elHw.style.color = '#a7f3d0';
          elHw.style.borderColor = '#059669';
        } else {
          elHw.innerHTML = '<i class=\"fa-solid fa-triangle-exclamation\"></i> ERRO RF / DESCONECTADO';
          elHw.style.background = '#7f1d1d';
          elHw.style.color = '#fecaca';
          elHw.style.borderColor = '#dc2626';
        }
      }

      const elContact = document.getElementById('roverLoraContactBadge');
      if (elContact) {
        if (d.has_contact || (d.last_comm_seconds_ago !== undefined && d.last_comm_seconds_ago < 5)) {
          elContact.innerHTML = '<i class=\"fa-solid fa-link\"></i> COM PEDIDOS DA BASE';
          elContact.style.background = '#064e3b';
          elContact.style.color = '#a7f3d0';
          elContact.style.borderColor = '#059669';
        } else if (d.rx_polls > 0) {
          elContact.innerHTML = '<i class=\"fa-solid fa-clock-rotate-left\"></i> CONTACTO PERDIDO (>5s)';
          elContact.style.background = '#78350f';
          elContact.style.color = '#fde68a';
          elContact.style.borderColor = '#b45309';
        } else {
          elContact.innerHTML = '<i class=\"fa-solid fa-clock\"></i> A AGUARDAR BASE';
          elContact.style.background = '#334155';
          elContact.style.color = '#cbd5e1';
          elContact.style.borderColor = '#475569';
        }
      }

      const elRx = document.getElementById('roverLoraRxPolls');
      if (elRx) elRx.innerText = d.rx_polls || 0;

      const elTx = document.getElementById('roverLoraTxTelems');
      if (elTx) elTx.innerText = d.tx_telemetry || 0;

      const elAgo = document.getElementById('roverLoraLastRxAgo');
      const elSub = document.getElementById('roverLoraLastRxSub');
      if (elAgo) {
        const ago = d.last_comm_seconds_ago;
        if (ago === undefined || ago === null || ago >= 900000 || ago === 999999) {
          elAgo.innerText = 'Nunca';
          elAgo.style.color = 'var(--yellow)';
          if (elSub) elSub.innerText = 'Nenhum pedido recebido da Base ainda';
        } else if (ago <= 3) {
          elAgo.innerText = ago + 's atrás';
          elAgo.style.color = 'var(--green)';
          if (elSub) elSub.innerText = 'Recebendo pedidos em tempo real';
        } else if (ago < 10) {
          elAgo.innerText = ago + 's atrás';
          elAgo.style.color = 'var(--yellow)';
          if (elSub) elSub.innerText = 'Pedido recente';
        } else {
          elAgo.innerText = ago + 's atrás';
          elAgo.style.color = 'var(--red)';
          if (elSub) elSub.innerText = 'Sem pedidos da Base (>10s)';
        }
      }

      const elSig = document.getElementById('roverLoraSignal');
      if (elSig) {
        if (d.rx_polls > 0 && d.rssi !== 0) {
          elSig.innerText = d.rssi.toFixed(1) + ' dBm / ' + (d.snr ? d.snr.toFixed(1) : '0.0') + ' dB';
          elSig.style.color = d.rssi > -95 ? 'var(--green)' : 'var(--yellow)';
        } else {
          elSig.innerText = '-- dBm / -- dB';
          elSig.style.color = 'var(--muted)';
        }
      }
    })
    .catch(() => {});
}

function triggerRoverLoraTelem() {
  const btn = document.getElementById('btnForceTelem');
  const fb = document.getElementById('roverTelemFeedback');
  if (btn) btn.disabled = true;
  if (fb) fb.innerText = 'A transmitir...';

  fetch('/api/lora/send_telem', { method: 'POST' })
    .then(r => r.json())
    .then(d => {
      if (fb) fb.innerText = 'Telemetria enviada!';
      setTimeout(() => {
        refreshRoverLoraStatus();
        if (fb) fb.innerText = '';
        if (btn) btn.disabled = false;
      }, 1000);
    })
    .catch(e => {
      if (fb) fb.innerText = 'Erro ao enviar';
      if (btn) btn.disabled = false;
    });
}

setInterval(refreshRoverLoraStatus, 1500);
setTimeout(refreshRoverLoraStatus, 300);
</script>
"""

BASE_LCD_CARD = """
<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-sun"></i> Brilho do Ecrã (Display LCD ST7789)</span>
    <span id="brightValBadge" class="badge" style="background:#1e293b;color:var(--primary);font-size:0.9rem;font-weight:700;">85%</span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Ajuste o brilho da retroiluminação por PWM (LEDC GPIO 22). Ao mover o cursor, o ecrã atualiza em tempo real.
  </p>

  <div style="background:rgba(0,0,0,0.25);padding:18px;border-radius:12px;border:1px solid var(--card-border);">
    <div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:10px;">
      <span style="font-size:0.85rem;color:var(--muted);"><i class="fa-solid fa-moon"></i> 5% Mínimo</span>
      <span id="brightDisplayVal" style="font-size:1.8rem;font-weight:700;color:var(--primary);">85%</span>
      <span style="font-size:0.85rem;color:var(--muted);"><i class="fa-solid fa-sun"></i> 100% Máximo</span>
    </div>
    <input type="range" id="cfg_bright" min="5" max="100" step="1" value="85" class="slider" oninput="onBrightSlide(this.value)" onchange="onBrightChange(this.value)">

    <div style="display:flex;gap:8px;margin-top:16px;flex-wrap:wrap;">
      <button type="button" onclick="setPreset(25)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-moon"></i> 25% (Poupança)</button>
      <button type="button" onclick="setPreset(50)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-cloud-sun"></i> 50% (Normal)</button>
      <button type="button" onclick="setPreset(75)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-sun"></i> 75% (Dia)</button>
      <button type="button" onclick="setPreset(100)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-bolt"></i> 100% (Sol Máximo)</button>
    </div>
  </div>
</div>

<div class="card" id="baseC6LedConfigCard">
  <div class="card-title">
    <span><i class="fa-solid fa-lightbulb" style="color:#38bdf8;"></i> LED RGB do Coprocessador C6 — Cor por Modo &amp; Intensidade</span>
    <span id="c6LedBrightBadge" class="badge" style="background:#1e293b;color:#38bdf8;font-size:0.9rem;font-weight:700;">80%</span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Personalize a intensidade global (0% a 100%) e a cor do LED RGB endereçável do Coprocessador ESP32-C6 (GPIO 8) e do Master para cada estado operacional da Estação Base.
  </p>

  <!-- Slider de Intensidade Global do LED da C6 -->
  <div style="background:rgba(0,0,0,0.25);padding:18px;border-radius:12px;border:1px solid var(--card-border);margin-bottom:16px;">
    <div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:10px;">
      <span style="font-size:0.85rem;color:var(--muted);"><i class="fa-solid fa-power-off"></i> 0% Desligado</span>
      <span id="c6LedBrightDisplayVal" style="font-size:1.75rem;font-weight:700;color:#38bdf8;">80%</span>
      <span style="font-size:0.85rem;color:var(--muted);"><i class="fa-solid fa-sun"></i> 100% Máximo</span>
    </div>
    <input type="range" id="cfg_c6_led_bright" min="0" max="100" step="1" value="80" class="slider" style="accent-color:#38bdf8;" oninput="onC6LedBrightSlide(this.value)" onchange="onC6LedBrightChange(this.value)">
    <div style="display:flex;gap:8px;margin-top:14px;flex-wrap:wrap;">
      <button type="button" onclick="setC6LedBrightPreset(0)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">0% (Off)</button>
      <button type="button" onclick="setC6LedBrightPreset(25)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">25% (Noturno)</button>
      <button type="button" onclick="setC6LedBrightPreset(50)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">50% (Médio)</button>
      <button type="button" onclick="setC6LedBrightPreset(80)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">80% (Padrão)</button>
      <button type="button" onclick="setC6LedBrightPreset(100)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">100% (Sol Máximo)</button>
    </div>
  </div>

  <!-- Grelha de Cores por Estado Operacional (5 Modos da Estação Base) -->
  <div class="grid-2" style="margin-bottom:16px;">
    <div style="background:rgba(15,23,42,0.65);padding:12px 14px;border-radius:10px;border:1px solid var(--card-border);display:flex;align-items:center;justify-content:space-between;gap:10px;">
      <div style="min-width:0;flex:1;">
        <div style="font-weight:700;font-size:0.9rem;color:var(--text);display:flex;align-items:center;gap:6px;">
          <span id="c6ModeDot_0" style="display:inline-block;width:10px;height:10px;border-radius:50%;background:#A855F7;box-shadow:0 0 8px #A855F7;"></span>
          <i class="fa-solid fa-box-archive" style="color:var(--muted);font-size:0.8rem;"></i> Storage (Standby)
        </div>
        <div style="font-size:0.75rem;color:var(--muted);margin-top:2px;">Estação em repouso / fora de prova</div>
      </div>
      <div style="display:flex;align-items:center;gap:6px;">
        <input type="color" id="c6ModeColor_0" value="#A855F7" onchange="onC6ModeColorPick(0, this.value)" style="width:42px;height:36px;padding:2px;border-radius:8px;border:1px solid var(--card-border);background:#0f172a;cursor:pointer;margin:0;">
        <span id="c6ModeHex_0" style="font-family:monospace;font-size:0.78rem;color:var(--muted);width:62px;">#A855F7</span>
        <button type="button" onclick="testC6ModeColor(0)" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" title="Testar cor durante 3s no LED físico"><i class="fa-solid fa-eye"></i></button>
      </div>
    </div>

    <div style="background:rgba(15,23,42,0.65);padding:12px 14px;border-radius:10px;border:1px solid var(--card-border);display:flex;align-items:center;justify-content:space-between;gap:10px;">
      <div style="min-width:0;flex:1;">
        <div style="font-weight:700;font-size:0.9rem;color:var(--text);display:flex;align-items:center;gap:6px;">
          <span id="c6ModeDot_1" style="display:inline-block;width:10px;height:10px;border-radius:50%;background:#F59E0B;box-shadow:0 0 8px #F59E0B;"></span>
          <i class="fa-solid fa-hourglass-half" style="color:var(--muted);font-size:0.8rem;"></i> Waiting Rover List
        </div>
        <div style="font-size:0.75rem;color:var(--muted);margin-top:2px;">Conectada ao Portal à espera de lista</div>
      </div>
      <div style="display:flex;align-items:center;gap:6px;">
        <input type="color" id="c6ModeColor_1" value="#F59E0B" onchange="onC6ModeColorPick(1, this.value)" style="width:42px;height:36px;padding:2px;border-radius:8px;border:1px solid var(--card-border);background:#0f172a;cursor:pointer;margin:0;">
        <span id="c6ModeHex_1" style="font-family:monospace;font-size:0.78rem;color:var(--muted);width:62px;">#F59E0B</span>
        <button type="button" onclick="testC6ModeColor(1)" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" title="Testar cor durante 3s no LED físico"><i class="fa-solid fa-eye"></i></button>
      </div>
    </div>

    <div style="background:rgba(15,23,42,0.65);padding:12px 14px;border-radius:10px;border:1px solid var(--card-border);display:flex;align-items:center;justify-content:space-between;gap:10px;">
      <div style="min-width:0;flex:1;">
        <div style="font-weight:700;font-size:0.9rem;color:var(--text);display:flex;align-items:center;gap:6px;">
          <span id="c6ModeDot_2" style="display:inline-block;width:10px;height:10px;border-radius:50%;background:#06B6D4;box-shadow:0 0 8px #06B6D4;"></span>
          <i class="fa-solid fa-anchor" style="color:var(--muted);font-size:0.8rem;"></i> Idle (Lista Pronta)
        </div>
        <div style="font-size:0.75rem;color:var(--muted);margin-top:2px;">Frota carregada e pronta para largada</div>
      </div>
      <div style="display:flex;align-items:center;gap:6px;">
        <input type="color" id="c6ModeColor_2" value="#06B6D4" onchange="onC6ModeColorPick(2, this.value)" style="width:42px;height:36px;padding:2px;border-radius:8px;border:1px solid var(--card-border);background:#0f172a;cursor:pointer;margin:0;">
        <span id="c6ModeHex_2" style="font-family:monospace;font-size:0.78rem;color:var(--muted);width:62px;">#06B6D4</span>
        <button type="button" onclick="testC6ModeColor(2)" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" title="Testar cor durante 3s no LED físico"><i class="fa-solid fa-eye"></i></button>
      </div>
    </div>

    <div style="background:rgba(15,23,42,0.65);padding:12px 14px;border-radius:10px;border:1px solid var(--card-border);display:flex;align-items:center;justify-content:space-between;gap:10px;">
      <div style="min-width:0;flex:1;">
        <div style="font-weight:700;font-size:0.9rem;color:var(--text);display:flex;align-items:center;gap:6px;">
          <span id="c6ModeDot_3" style="display:inline-block;width:10px;height:10px;border-radius:50%;background:#10B981;box-shadow:0 0 8px #10B981;"></span>
          <i class="fa-solid fa-rocket" style="color:var(--muted);font-size:0.8rem;"></i> Go (Em Missão)
        </div>
        <div style="font-size:0.75rem;color:var(--muted);margin-top:2px;">Regata ativa com polling LoRa em tempo real</div>
      </div>
      <div style="display:flex;align-items:center;gap:6px;">
        <input type="color" id="c6ModeColor_3" value="#10B981" onchange="onC6ModeColorPick(3, this.value)" style="width:42px;height:36px;padding:2px;border-radius:8px;border:1px solid var(--card-border);background:#0f172a;cursor:pointer;margin:0;">
        <span id="c6ModeHex_3" style="font-family:monospace;font-size:0.78rem;color:var(--muted);width:62px;">#10B981</span>
        <button type="button" onclick="testC6ModeColor(3)" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" title="Testar cor durante 3s no LED físico"><i class="fa-solid fa-eye"></i></button>
      </div>
    </div>

    <div style="background:rgba(15,23,42,0.65);padding:12px 14px;border-radius:10px;border:1px solid var(--card-border);display:flex;align-items:center;justify-content:space-between;gap:10px;">
      <div style="min-width:0;flex:1;">
        <div style="font-weight:700;font-size:0.9rem;color:var(--text);display:flex;align-items:center;gap:6px;">
          <span id="c6ModeDot_4" style="display:inline-block;width:10px;height:10px;border-radius:50%;background:#EF4444;box-shadow:0 0 8px #EF4444;"></span>
          <i class="fa-solid fa-triangle-exclamation" style="color:var(--muted);font-size:0.8rem;"></i> Erro LoRa / Alerta RF
        </div>
        <div style="font-size:0.75rem;color:var(--muted);margin-top:2px;">Pisca a 2 Hz se o rádio SX1278 falhar</div>
      </div>
      <div style="display:flex;align-items:center;gap:6px;">
        <input type="color" id="c6ModeColor_4" value="#EF4444" onchange="onC6ModeColorPick(4, this.value)" style="width:42px;height:36px;padding:2px;border-radius:8px;border:1px solid var(--card-border);background:#0f172a;cursor:pointer;margin:0;">
        <span id="c6ModeHex_4" style="font-family:monospace;font-size:0.78rem;color:var(--muted);width:62px;">#EF4444</span>
        <button type="button" onclick="testC6ModeColor(4)" class="btn btn-secondary" style="padding:6px 10px;font-size:0.75rem;" title="Testar cor durante 3s no LED físico"><i class="fa-solid fa-eye"></i></button>
      </div>
    </div>
  </div>

  <div style="display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:10px;">
    <div style="display:flex;gap:8px;flex-wrap:wrap;">
      <button type="button" onclick="saveAllC6LedConfig()" class="btn btn-primary">
        <i class="fa-solid fa-floppy-disk"></i> Guardar Cores &amp; Intensidade
      </button>
      <button type="button" onclick="resetC6LedDefaults()" class="btn btn-secondary">
        <i class="fa-solid fa-rotate-left"></i> Repor Cores Padrão
      </button>
    </div>
    <span id="c6LedFeedback" style="font-size:0.82rem;color:var(--green);font-weight:600;"></span>
  </div>
</div>

<!-- Card 3b: Definir Animação e Sinalização Náutica nos Rovers por Modo (0 a 6) via LoRa -->
<div class="card" style="border-color:#a855f7;" id="roverLedAnimsCard">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
    <span><i class="fa-solid fa-wand-magic-sparkles" style="color:#a855f7;"></i> Animação e Sinalização Náutica dos Rovers por Modo (0 a 6) — Controlo Remoto LoRa</span>
    <span class="badge" style="background:#3b0764;color:#e9d5ff;border:1px solid #7e22ce;">MULTI-SELEÇÃO &amp; ENVIO LORA</span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
    Defina a partir da Estação Base qual a <strong>animação náutica</strong> (ou <strong>combinação de animações</strong>) que os Rovers devem executar na fita de LEDs WS2812B em cada modo de operação (<strong>0=IDLE</strong> a <strong>6=FAILSAFE</strong>). Pode enviar para o Rover ativo ou para todos os Rovers da frota via LoRa 433 MHz.
  </p>
  <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:10px;margin-bottom:14px;" id="baseRoverLedModeGrid"></div>
  <div style="display:flex;flex-wrap:wrap;gap:10px;align-items:center;">
    <button type="button" onclick="sendRoverLedModeAnims(false)" class="btn btn-primary" style="background:#7e22ce;color:#fff;">
      <i class="fa-solid fa-satellite-dish"></i> Enviar para Rover Selecionado (LoRa)
    </button>
    <button type="button" onclick="sendRoverLedModeAnims(true)" class="btn btn-primary" style="background:#0284c7;color:#fff;">
      <i class="fa-solid fa-tower-broadcast"></i> Enviar para TODOS os Rovers da Frota
    </button>
    <button type="button" onclick="resetRoverLedModeAnims()" class="btn btn-secondary">
      <i class="fa-solid fa-rotate-left"></i> Repor Padrão Náutico
    </button>
    <span id="roverLedAnimsFeedback" style="font-size:0.82rem;color:var(--green);font-weight:600;"></span>
  </div>
</div>
<script>
let slideTimer = null;
let c6LedSlideTimer = null;
function onBrightSlide(v) {
  const elVal = document.getElementById('brightDisplayVal');
  if (elVal) elVal.innerText = v + '%';
  const elBadge = document.getElementById('brightValBadge');
  if (elBadge) elBadge.innerText = v + '%';
  if (slideTimer) clearTimeout(slideTimer);
  slideTimer = setTimeout(() => {
    fetch('/api/display/brightness?val=' + v, { method: 'POST' }).catch(() => {});
  }, 60);
}
function onBrightChange(v) {
  fetch('/api/display/brightness?val=' + v, { method: 'POST' }).catch(() => {});
}
function setPreset(v) {
  const el = document.getElementById('cfg_bright');
  if (el) el.value = v;
  onBrightSlide(v);
  onBrightChange(v);
}
function showC6LedFeedback(msg, isErr = false) {
  const fb = document.getElementById('c6LedFeedback');
  if (!fb) return;
  fb.style.color = isErr ? 'var(--red)' : 'var(--green)';
  fb.innerText = msg;
  setTimeout(() => { if (fb.innerText === msg) fb.innerText = ''; }, 3000);
}
function parseC6Brt(v, def = 80) {
  const n = parseInt(v, 10);
  return Number.isNaN(n) ? def : Math.max(0, Math.min(100, n));
}
function onC6LedBrightSlide(v) {
  const bVal = parseC6Brt(v, 80);
  const d = document.getElementById('c6LedBrightDisplayVal');
  if (d) d.innerText = bVal + '%';
  const b = document.getElementById('c6LedBrightBadge');
  if (b) b.innerText = bVal + '%';
  if (c6LedSlideTimer) clearTimeout(c6LedSlideTimer);
  c6LedSlideTimer = setTimeout(() => {
    fetch('/api/control/c6_led', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ brightness: bVal })
    }).catch(() => {});
  }, 80);
}
function onC6LedBrightChange(v) {
  const bVal = parseC6Brt(v, 80);
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ brightness: bVal })
  })
  .then(r => r.json())
  .then(d => {
    if (d.success) showC6LedFeedback('Intensidade LED C6: ' + (d.c6_led_brightness ?? bVal) + '%');
  })
  .catch(() => {});
}
function setC6LedBrightPreset(v) {
  const bVal = parseC6Brt(v, 80);
  const el = document.getElementById('cfg_c6_led_bright');
  if (el) el.value = bVal;
  onC6LedBrightSlide(bVal);
  onC6LedBrightChange(bVal);
}
function applyC6ModeUiColor(idx, hex) {
  if (!hex) return;
  const h = hex.toUpperCase();
  const inp = document.getElementById('c6ModeColor_' + idx);
  if (inp) inp.value = h;
  const txt = document.getElementById('c6ModeHex_' + idx);
  if (txt) txt.innerText = h;
  const dot = document.getElementById('c6ModeDot_' + idx);
  if (dot) {
    dot.style.background = h;
    dot.style.boxShadow = '0 0 8px ' + h;
  }
}
function onC6ModeColorPick(idx, hex) {
  applyC6ModeUiColor(idx, hex);
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ mode_idx: idx, color: hex })
  })
  .then(r => r.json())
  .then(d => {
    if (d.success) showC6LedFeedback(d.msg || 'Cor atualizada!');
  })
  .catch(() => {});
}
function testC6ModeColor(idx) {
  const inp = document.getElementById('c6ModeColor_' + idx);
  const hex = inp ? inp.value : '#38BDF8';
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ test_color: hex })
  })
  .then(r => r.json())
  .then(d => {
    if (d.success) showC6LedFeedback('A testar ' + hex.toUpperCase() + ' no LED C6 (3s)...');
  })
  .catch(() => {});
}
function saveAllC6LedConfig() {
  const brt = parseC6Brt(document.getElementById('cfg_c6_led_bright')?.value, 80);
  const colors = [];
  for (let i = 0; i < 5; i++) {
    colors.push(document.getElementById('c6ModeColor_' + i)?.value || '#A855F7');
  }
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ brightness: brt, colors: colors })
  })
  .then(r => r.json())
  .then(d => {
    if (d.success) showC6LedFeedback('Configuração do LED C6 guardada!');
  })
  .catch(() => showC6LedFeedback('Erro ao guardar', true));
}
function resetC6LedDefaults() {
  if (!confirm('Repor as cores padrão e intensidade (80%) do LED do Coprocessador C6?')) return;
  fetch('/api/control/c6_led', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ reset_defaults: true })
  })
  .then(r => r.json())
  .then(d => {
    if (d.success) {
      const brt = d.c6_led_brightness ?? 80;
      const el = document.getElementById('cfg_c6_led_bright');
      if (el) el.value = brt;
      const dv = document.getElementById('c6LedBrightDisplayVal');
      if (dv) dv.innerText = brt + '%';
      const bg = document.getElementById('c6LedBrightBadge');
      if (bg) bg.innerText = brt + '%';
      if (Array.isArray(d.c6_mode_colors)) {
        d.c6_mode_colors.forEach((c, idx) => applyC6ModeUiColor(idx, c));
      }
      showC6LedFeedback('Cores padrão repostas!');
    }
  })
  .catch(() => {});
}
fetch('/api/display').then(r=>r.json()).then(d=>{
  const b = d.screen_brightness ?? d.brightness ?? 85;
  const el = document.getElementById('cfg_bright');
  if (el) el.value = b;
  const elVal = document.getElementById('brightDisplayVal');
  if (elVal) elVal.innerText = b + '%';
  const elBadge = document.getElementById('brightValBadge');
  if (elBadge) elBadge.innerText = b + '%';
  if (d.c6_led_brightness !== undefined) {
    const cb = d.c6_led_brightness;
    const cel = document.getElementById('cfg_c6_led_bright');
    if (cel) cel.value = cb;
    const cval = document.getElementById('c6LedBrightDisplayVal');
    if (cval) cval.innerText = cb + '%';
    const cbg = document.getElementById('c6LedBrightBadge');
    if (cbg) cbg.innerText = cb + '%';
  }
  if (Array.isArray(d.c6_mode_colors)) {
    d.c6_mode_colors.forEach((col, idx) => applyC6ModeUiColor(idx, col));
  }
  if (Array.isArray(d.rover_led_mode_anims) && d.rover_led_mode_anims.length === 7) {
    for (let i = 0; i < 7; i++) baseRoverLedAnims[i] = parseInt(d.rover_led_mode_anims[i], 10) & 0x7F;
    renderBaseRoverLedAnims();
  }
}).catch(()=>{});

const BASE_ROVER_ANIM_DEFS = [
  { bit: 0x01, name: 'Strobe', color: '#eab308' },
  { bit: 0x02, name: 'NAV BB/EB', color: '#10b981' },
  { bit: 0x04, name: 'Beacon', color: '#0284c7' },
  { bit: 0x08, name: 'Rainbow', color: '#a855f7' },
  { bit: 0x10, name: 'Chase', color: '#f97316' },
  { bit: 0x20, name: 'Police', color: '#ef4444' },
  { bit: 0x40, name: 'Boia Regata', color: '#ec4899' }
];
const BASE_ROVER_MODE_INFO = [
  { id: 0, title: '0 • IDLE (Espera)', def: 0x04 },
  { id: 1, title: '1 • MANUAL', def: 0x02 },
  { id: 2, title: '2 • HOLDING STATION', def: 0x40 },
  { id: 3, title: '3 • ANCHORED (Ancorado)', def: 0x04 },
  { id: 4, title: '4 • MOVING TO TARGET', def: 0x02 },
  { id: 5, title: '5 • RTL (Regresso)', def: 0x03 },
  { id: 6, title: '6 • FAILSAFE / SOS', def: 0x21 }
];
let baseRoverLedAnims = BASE_ROVER_MODE_INFO.map(m => m.def);

function describeBaseRoverAnimMask(mask) {
  if (!mask) return 'DESLIGADO (OFF)';
  return BASE_ROVER_ANIM_DEFS.filter(a => (mask & a.bit) !== 0).map(a => a.name).join(' + ');
}

function renderBaseRoverLedAnims() {
  const grid = document.getElementById('baseRoverLedModeGrid');
  if (!grid) return;
  grid.innerHTML = BASE_ROVER_MODE_INFO.map(m => {
    const mask = baseRoverLedAnims[m.id] || 0;
    const isOff = (mask === 0);
    const chips = [
      `<button type="button" onclick="toggleBaseRoverAnimBit(${m.id}, 0)" style="padding:3px 8px;border-radius:999px;font-size:0.7rem;font-weight:700;cursor:pointer;border:1px solid ${isOff ? '#ef4444' : '#334155'};background:${isOff ? 'rgba(239,68,68,0.2)' : '#0f172a'};color:${isOff ? '#fca5a5' : '#94a3b8'};">OFF</button>`
    ].concat(BASE_ROVER_ANIM_DEFS.map(a => {
      const on = (mask & a.bit) !== 0;
      return `<button type="button" onclick="toggleBaseRoverAnimBit(${m.id}, ${a.bit})" style="padding:3px 8px;border-radius:999px;font-size:0.7rem;font-weight:700;cursor:pointer;border:1px solid ${on ? a.color : '#334155'};background:${on ? a.color : '#0f172a'};color:${on ? '#fff' : '#94a3b8'};">${a.name}</button>`;
    })).join('');
    return `<div style="background:#0b1120;border:1px solid var(--border);border-radius:10px;padding:10px;">
      <div style="font-weight:700;font-size:0.82rem;color:var(--text);margin-bottom:2px;">${m.title}</div>
      <div style="font-size:0.7rem;color:#c084fc;font-weight:600;margin-bottom:6px;">Ativo: ${describeBaseRoverAnimMask(mask)}</div>
      <div style="display:flex;flex-wrap:wrap;gap:4px;">${chips}</div>
    </div>`;
  }).join('');
}

function toggleBaseRoverAnimBit(modeIdx, bit) {
  if (bit === 0) {
    baseRoverLedAnims[modeIdx] = 0;
  } else {
    baseRoverLedAnims[modeIdx] = (baseRoverLedAnims[modeIdx] || 0) ^ bit;
  }
  renderBaseRoverLedAnims();
}

function showRoverLedAnimsFeedback(msg, isErr = false) {
  const fb = document.getElementById('roverLedAnimsFeedback');
  if (!fb) return;
  fb.style.color = isErr ? 'var(--red)' : 'var(--green)';
  fb.innerText = msg;
  setTimeout(() => { if (fb.innerText === msg) fb.innerText = ''; }, 4000);
}

function sendRoverLedModeAnims(allRovers) {
  fetch('/api/control/rover_leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ rover_id: allRovers ? 255 : 0, led_mode_anims: baseRoverLedAnims })
  })
  .then(r => r.json())
  .then(d => {
    if (d.success) showRoverLedAnimsFeedback(d.msg || 'Animações enviadas via LoRa!');
    else showRoverLedAnimsFeedback(d.error || 'Erro ao enviar', true);
  })
  .catch(() => showRoverLedAnimsFeedback('Erro de comunicação', true));
}

function resetRoverLedModeAnims() {
  if (!confirm('Repor o mapeamento náutico padrão nos Rovers e enviar via LoRa?')) return;
  fetch('/api/control/rover_leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ reset_defaults: true, rover_id: 255 })
  })
  .then(r => r.json())
  .then(d => {
    if (d.success && Array.isArray(d.rover_led_mode_anims)) {
      baseRoverLedAnims = d.rover_led_mode_anims.map(v => parseInt(v, 10) & 0x7F);
      renderBaseRoverLedAnims();
      showRoverLedAnimsFeedback(d.msg || 'Padrão náutico reposto!');
    }
  })
  .catch(() => {});
}
renderBaseRoverLedAnims();
</script>
"""

BASE_OTA_CARD = """
<!-- Secção OTA (Dual ESP32-C6 Base Station) -->
<div class="card" style="border-color:var(--primary);margin-top:24px;">
  <div class="card-title">
    <span><i class="fa-solid fa-cloud-arrow-up"></i> Atualização de Firmware Over-The-Air (OTA)</span>
    <span class="badge" style="background:#1e293b;color:var(--primary);font-size:0.85rem;font-weight:700;">Dual ESP32-C6 Base</span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Envie um único pacote <code>base_firmware.zip</code> contendo os binários de ambos os processadores (ou um ficheiro <code>.bin</code> individual).
    A atualização é sequencial e à prova de falhas: o <strong>Coprocessador C6 (LoRa 433MHz)</strong> é atualizado e validado primeiro, seguido pelo <strong>Master Lafvin</strong>.
  </p>

  <!-- Informações de Versão Ativa dos Módulos -->
  <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-bottom:16px;">
    <div style="background:rgba(15,23,42,0.7);padding:14px;border-radius:8px;border:1px solid var(--card-border);">
      <div style="color:var(--muted);font-size:0.75rem;text-transform:uppercase;font-weight:600;margin-bottom:4px;">
        <i class="fa-solid fa-microchip" style="color:var(--primary);margin-right:6px;"></i>Master Lafvin (LCD+SD+WiFi)
      </div>
      <div id="fwLafvinVer" style="font-size:1.3rem;font-weight:700;color:var(--green);">v2.1.0</div>
      <div style="color:var(--muted);font-size:0.7rem;margin-top:2px;">ST7789 Display, MicroSD, Web & Gestão</div>
    </div>
    <div style="background:rgba(15,23,42,0.7);padding:14px;border-radius:8px;border:1px solid var(--card-border);">
      <div style="color:var(--muted);font-size:0.75rem;text-transform:uppercase;font-weight:600;margin-bottom:4px;">
        <i class="fa-solid fa-satellite-dish" style="color:var(--yellow);margin-right:6px;"></i>Coprocessador C6 (LoRa 433MHz)
      </div>
      <div id="fwC6Ver" style="font-size:1.3rem;font-weight:700;color:var(--yellow);">A detetar...</div>
      <div style="color:var(--muted);font-size:0.7rem;margin-top:2px;">LoRa SX1278 (Hardware FSPI dedicado)</div>
    </div>
  </div>

  <div id="otaDropZone" style="background:rgba(0,0,0,0.25);padding:24px;border-radius:12px;border:2px dashed var(--card-border);text-align:center;transition:all 0.3s;"
       ondragover="event.preventDefault();this.style.borderColor='var(--primary)';"
       ondragleave="this.style.borderColor='var(--card-border)';"
       ondrop="event.preventDefault();this.style.borderColor='var(--card-border)';if(event.dataTransfer.files.length)onOtaFileSelected(event.dataTransfer.files[0]);">
    <i class="fa-solid fa-file-zipper" style="font-size:2.8rem;color:var(--primary);margin-bottom:12px;display:inline-block;"></i>
    <div style="font-size:1.05rem;font-weight:600;margin-bottom:6px;">Arraste o pacote <code>base_firmware.zip</code> para aqui</div>
    <div style="font-size:0.85rem;color:var(--muted);margin-bottom:16px;">Ou clique abaixo para selecionar o ficheiro (.zip com base_c6.bin + base_lafvin.bin)</div>
    <input type="file" id="otaFileInput" accept=".zip,.bin" style="display:none;" onchange="if(this.files.length)onOtaFileSelected(this.files[0])">
    <button type="button" class="btn btn-secondary" onclick="document.getElementById('otaFileInput').click()" style="padding:10px 20px;">
      <i class="fa-solid fa-folder-open"></i> Escolher Ficheiro de Firmware
    </button>
    <div style="margin-top:14px;display:flex;align-items:center;gap:8px;justify-content:center;background:rgba(255,255,255,0.03);padding:10px;border-radius:8px;border:1px solid rgba(255,255,255,0.06);">
      <input type="checkbox" id="otaSkipC6" style="cursor:pointer;width:18px;height:18px;accent-color:var(--primary);">
      <label for="otaSkipC6" style="font-size:0.85rem;color:var(--text);cursor:pointer;user-select:none;">
        <strong>Ignorar Coprocessador C6</strong> (atualizar apenas Master Lafvin se C6 estiver desligado)
      </label>
    </div>
  </div>

  <!-- Painel de Progresso do OTA -->
  <div id="otaProgressPanel" style="display:none;margin-top:20px;background:#0b1120;padding:18px;border-radius:10px;border:1px solid var(--card-border);">
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;">
      <span id="otaStepTitle" style="font-weight:700;color:var(--primary);font-size:0.95rem;">
        <i class="fa-solid fa-spinner fa-spin"></i> A preparar atualização...
      </span>
      <span id="otaPercentText" style="font-weight:700;font-size:1rem;color:var(--text);">0%</span>
    </div>
    <div style="background:#1e293b;border-radius:6px;height:12px;overflow:hidden;margin-bottom:12px;">
      <div id="otaProgressBar" style="width:0%;height:100%;background:linear-gradient(90deg, #06b6d4, #10b981);transition:width 0.3s ease;"></div>
    </div>
    <div id="otaLogConsole" style="background:#030712;padding:12px;border-radius:6px;font-family:monospace;font-size:0.75rem;max-height:140px;overflow-y:auto;color:#94a3b8;line-height:1.5;">
      <div>[OTA] À espera de comando...</div>
    </div>
    <div style="display:flex;gap:10px;justify-content:space-between;align-items:center;margin-top:12px;flex-wrap:wrap;">
      <button type="button" id="btnCancelOta" onclick="cancelActiveOta()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;background:#334155;border:1px solid #475569;">
        <i class="fa-solid fa-xmark"></i> Cancelar OTA e Restaurar Ecrã
      </button>
      <button type="button" id="btnSkipC6ToLafvin" onclick="skipC6AndFlashLafvin()" class="btn" style="display:none;padding:6px 14px;font-size:0.8rem;background:#d97706;color:#fff;font-weight:600;">
        <i class="fa-solid fa-forward-step"></i> Ignorar C6 e Gravar Master Lafvin
      </button>
    </div>
  </div>
</div>

<script>
let currentOtaLafvinBlob = null;
let otaInProgress = false;
let otaC6AbortRequested = false;

window.addEventListener('beforeunload', function(e) {
  if (otaInProgress) {
    e.preventDefault();
    e.returnValue = 'Uma atualização OTA está em curso. Se sair da página agora, a gravação será interrompida!';
    return e.returnValue;
  }
});

async function cancelActiveOta() {
  otaC6AbortRequested = true;
  otaLog('A solicitar cancelamento de OTA e restauro do ecrã LCD...', '#f59e0b');
  try {
    const res = await fetch('/api/ota/cancel', { method: 'POST' });
    const j = await res.json();
    otaLog('✔ ' + (j.msg || 'OTA cancelado com sucesso.'), '#10b981');
  } catch(e) {
    otaLog('Aviso ao contactar /api/ota/cancel: ' + e.message, '#f59e0b');
  }
  otaInProgress = false;
  setOtaProgress(0, 'OTA Cancelado. Operação normal restaurada.', false);
  const skipBtn = document.getElementById('btnSkipC6ToLafvin');
  if (skipBtn) skipBtn.style.display = 'none';
}

async function skipC6AndFlashLafvin() {
  otaC6AbortRequested = true;
  const skipBtn = document.getElementById('btnSkipC6ToLafvin');
  if (skipBtn) skipBtn.style.display = 'none';
  otaLog('A ignorar Coprocessador C6 e a avançar para gravação do Master Lafvin...', '#d97706');
  if (currentOtaLafvinBlob) {
    await performLafvinOta(currentOtaLafvinBlob);
  } else {
    otaLog('Nenhum binário lafvin.bin disponível para gravar.', '#ef4444');
    cancelActiveOta();
  }
}

function otaLog(msg, color) {
  const c = document.getElementById('otaLogConsole');
  if (!c) return;
  const line = document.createElement('div');
  line.innerText = '[' + new Date().toLocaleTimeString() + '] ' + msg;
  if (color) line.style.color = color;
  c.appendChild(line);
  c.scrollTop = c.scrollHeight;
}

function setOtaProgress(pct, title, isSpin = true) {
  const pBar = document.getElementById('otaProgressBar');
  const pTxt = document.getElementById('otaPercentText');
  const tEl  = document.getElementById('otaStepTitle');
  if (pBar) pBar.style.width = Math.min(100, Math.max(0, pct)) + '%';
  if (pTxt) pTxt.innerText = Math.round(pct) + '%';
  if (tEl && title) {
    tEl.innerHTML = (isSpin ? '<i class="fa-solid fa-spinner fa-spin"></i> ' : '') + title;
  }
}

async function parseZipBuffer(arrayBuffer) {
  const view = new DataView(arrayBuffer);
  let offset = 0;
  const files = {};
  while (offset + 30 <= arrayBuffer.byteLength) {
    const sig = view.getUint32(offset, true);
    if (sig !== 0x04034b50) break;
    const method = view.getUint16(offset + 8, true);
    const compSize = view.getUint32(offset + 18, true);
    const uncompSize = view.getUint32(offset + 22, true);
    const nameLen = view.getUint16(offset + 26, true);
    const extraLen = view.getUint16(offset + 28, true);
    const name = new TextDecoder().decode(new Uint8Array(arrayBuffer, offset + 30, nameLen));
    const compData = new Uint8Array(arrayBuffer, offset + 30 + nameLen + extraLen, compSize);
    
    let data;
    if (method === 0) {
      data = compData;
    } else if (method === 8) {
      const ds = new DecompressionStream('deflate-raw');
      const decompressed = new Response(new Blob([compData]).stream().pipeThrough(ds));
      const resBuf = await decompressed.arrayBuffer();
      data = new Uint8Array(resBuf);
    }
    if (data) {
      files[name.toLowerCase()] = { name: name, data: data, size: data.byteLength };
    }
    offset += 30 + nameLen + extraLen + compSize;
  }
  return files;
}

async function onOtaFileSelected(file) {
  if (!file) return;
  const panel = document.getElementById('otaProgressPanel');
  panel.style.display = 'block';
  document.getElementById('otaLogConsole').innerHTML = '';
  const skipBtn = document.getElementById('btnSkipC6ToLafvin');
  if (skipBtn) skipBtn.style.display = 'none';

  setOtaProgress(5, 'A analisar pacote ' + file.name + '...');
  otaLog('Ficheiro selecionado: ' + file.name + ' (' + Math.round(file.size/1024) + ' KB)');

  let c6Blob = null;
  let lafvinBlob = null;
  const webFiles = [];

  try {
    if (file.name.toLowerCase().endsWith('.zip')) {
      otaLog('A descompactar arquivo ZIP no navegador...');
      const buf = await file.arrayBuffer();
      const files = await parseZipBuffer(buf);
      
      for (const k in files) {
        const item = files[k];
        if (k.endsWith('c6.bin') || (k.includes('c6') && k.endsWith('.bin'))) {
          c6Blob = new Blob([item.data], { type: 'application/octet-stream' });
          otaLog('  -> Firmware C6: ' + item.name + ' (' + Math.round(item.size/1024) + ' KB)');
        } else if (k.endsWith('lafvin.bin') || ((k.includes('lafvin') || k.includes('master') || k.includes('base')) && k.endsWith('.bin'))) {
          lafvinBlob = new Blob([item.data], { type: 'application/octet-stream' });
          otaLog('  -> Firmware Master Lafvin: ' + item.name + ' (' + Math.round(item.size/1024) + ' KB)');
        } else if (k.startsWith('www/') || k.startsWith('system/')) {
          webFiles.push({ path: item.name, data: item.data, size: item.size });
        }
      }
      if (webFiles.length > 0) {
        otaLog('  -> Ficheiros Web & Sistema detetados no ZIP: ' + webFiles.length + ' ficheiros', '#06b6d4');
      }
    } else if (file.name.toLowerCase().endsWith('.bin')) {
      if (file.name.toLowerCase().includes('c6')) {
        c6Blob = file;
      } else {
        lafvinBlob = file;
      }
    }
  } catch (err) {
    otaLog('ERRO ao descompactar ZIP: ' + err.message, '#ef4444');
    setOtaProgress(0, 'Falha ao processar ficheiro', false);
    return;
  }

  if (!c6Blob && !lafvinBlob && webFiles.length === 0) {
    otaLog('ERRO: Nenhum firmware ou ficheiro web compatível encontrado no pacote!', '#ef4444');
    setOtaProgress(0, 'Nenhum item compatível detetado', false);
    return;
  }

  currentOtaLafvinBlob = lafvinBlob;
  otaInProgress = true;
  otaC6AbortRequested = false;

  // PASSO 1: Atualização dos ficheiros Web no Cartão MicroSD (se presentes)
  if (webFiles.length > 0) {
    setOtaProgress(5, 'A atualizar frontend no Cartão SD da Base (0/' + webFiles.length + ')...');
    otaLog('★ [Passo 1] A atualizar ' + webFiles.length + ' ficheiros web no Cartão MicroSD...', '#06b6d4');
    let okCount = 0;
    const createdDirs = new Set(['/', '/www']);
    for (let i = 0; i < webFiles.length; i++) {
      if (otaC6AbortRequested) return;
      const wf = webFiles[i];
      const parts = wf.path.split('/');
      const fileName = parts.pop();
      const dirPath = '/' + parts.join('/');
      
      // Assegura recursivamente a existência da pasta de destino no SD
      if (dirPath && dirPath !== '/' && !createdDirs.has(dirPath)) {
        const segs = dirPath.split('/').filter(Boolean);
        let curr = '';
        for (const s of segs) {
          curr += '/' + s;
          if (!createdDirs.has(curr)) {
            try {
              await fetch('/api/sd/mkdir', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ dir: curr, path: curr })
              });
              createdDirs.add(curr);
            } catch(e) {}
          }
        }
      }
      
      const pct = 5 + Math.round((i / webFiles.length) * 15); // 5% a 20%
      setOtaProgress(pct, 'A gravar /' + wf.path + ' (' + (i + 1) + '/' + webFiles.length + ')...');
      
      const blob = new Blob([wf.data], { type: 'application/octet-stream' });
      const formData = new FormData();
      formData.append('file', blob, fileName);
      try {
        const uploadUrl = '/api/sd/upload?dir=' + encodeURIComponent(dirPath) + '&ajax=1';
        const res = await fetch(uploadUrl, { method: 'POST', body: formData });
        const resJson = await res.json();
        if (resJson && resJson.success) {
          okCount++;
        } else {
          otaLog('  ⚠ Falha ao gravar /' + wf.path, '#f59e0b');
        }
      } catch (err) {
        otaLog('  ⚠ Erro de rede em /' + wf.path + ': ' + err.message, '#f59e0b');
      }
    }
    otaLog('✔ ' + okCount + '/' + webFiles.length + ' ficheiros web atualizados com sucesso no MicroSD!', '#10b981');
  }

  // PASSO 2: Atualização do Coprocessador C6
  const skipC6 = document.getElementById('otaSkipC6')?.checked;
  if (c6Blob && !skipC6) {
    const ok = await performC6Ota(c6Blob);
    if (!ok) {
      if (otaC6AbortRequested) return;
      otaLog('Processo interrompido no C6. Se o C6 estiver desligado, pode ignorá-lo.', '#ef4444');
      if (lafvinBlob) {
        const skipBtn = document.getElementById('btnSkipC6ToLafvin');
        if (skipBtn) skipBtn.style.display = 'inline-block';
        otaLog('Clique no botão "Ignorar C6 e Gravar Master Lafvin" para prosseguir com o Master.', '#f59e0b');
      }
      return;
    }
  } else if (c6Blob && skipC6) {
    otaLog('★ Coprocessador C6 ignorado conforme opção selecionada.', '#d97706');
  }

  // PASSO 3: Atualização do Master Lafvin
  if (lafvinBlob) {
    await performLafvinOta(lafvinBlob);
  } else {
    otaInProgress = false;
    setOtaProgress(100, 'Atualização concluída com sucesso!', false);
    otaLog('★ Todas as operações de atualização foram concluídas!', '#10b981');
  }
}

async function performC6Ota(blob) {
  setOtaProgress(15, '[Passo 1/2] A enviar c6.bin para o Master...');
  otaLog('A enviar binário C6 (' + Math.round(blob.size/1024) + ' KB) para o cartão SD...');

  const formData = new FormData();
  formData.append('file', blob, 'c6.bin');

  try {
    const res = await fetch('/api/ota/c6', { method: 'POST', body: formData });
    const json = await res.json();
    if (!json.success) {
      otaLog('ERRO ao enviar c6.bin: ' + (json.error || 'Erro desconhecido'), '#ef4444');
      setOtaProgress(15, 'Falha no envio do C6', false);
      return false;
    }
    otaLog('c6.bin gravado no SD! Comando de download transmitido ao Coprocessador C6.');
  } catch (e) {
    otaLog('Falha de rede ao enviar c6.bin: ' + e.message, '#ef4444');
    return false;
  }

  // Polling do estado do C6
  setOtaProgress(35, '[Passo 1/2] Coprocessador C6 a gravar Flash...');
  otaLog('A aguardar confirmação de gravação do Coprocessador C6...');

  for (let i = 0; i < 35; i++) {
    if (otaC6AbortRequested) return false;
    await new Promise(r => setTimeout(r, 1000));
    if (otaC6AbortRequested) return false;
    try {
      const sRes = await fetch('/api/ota/c6/status');
      const sJson = await sRes.json();
      otaLog('  -> C6 Status: ' + sJson.state + (sJson.detail ? ' (' + sJson.detail + ')' : ''));
      if (sJson.progress !== undefined && sJson.progress > 0) {
        const pct = 15 + Math.round(sJson.progress * 0.35); // 15% -> 50%
        setOtaProgress(pct, '[Passo 1/2] Coprocessador C6 a gravar Flash (' + sJson.progress + '%)...');
      }
      if (sJson.state === 'SUCCESS') {
        setOtaProgress(50, '[Passo 1/2] Coprocessador C6 atualizado com sucesso!', false);
        otaLog('✔ Coprocessador C6 gravado e reiniciado com sucesso!', '#10b981');
        await new Promise(r => setTimeout(r, 2000));
        return true;
      } else if (sJson.state && (sJson.state.startsWith('FAIL') || sJson.state === 'ERROR')) {
        otaLog('Falha no Coprocessador C6: ' + (sJson.detail || sJson.state), '#ef4444');
        setOtaProgress(35, 'Falha no C6: ' + sJson.state, false);
        return false;
      }
    } catch (e) {}

    // Se após 5 segundos ainda estiver a aguardar resposta do C6, disponibiliza a opção de pular direto para o Master Lafvin
    if (i >= 4 && currentOtaLafvinBlob) {
      const skipBtn = document.getElementById('btnSkipC6ToLafvin');
      if (skipBtn) skipBtn.style.display = 'inline-block';
    }
  }
  otaLog('Aviso: Timeout à espera de resposta do C6.', '#f59e0b');
  return false;
}

function performLafvinOta(blob) {
  return new Promise((resolve) => {
    setOtaProgress(55, '[Passo 2/2] A gravar Master Lafvin da Base...');
    otaLog('A enviar e gravar lafvin.bin na partição OTA do Master (' + Math.round(blob.size/1024) + ' KB)...');

    const xhr = new XMLHttpRequest();
    xhr.open('POST', '/api/ota/lafvin', true);

    xhr.upload.onprogress = function(e) {
      if (e.lengthComputable) {
        const pct = 55 + (e.loaded / e.total) * 40; // 55% a 95%
        setOtaProgress(pct, '[Passo 2/2] A gravar Master Lafvin (' + Math.round(e.loaded/1024) + '/' + Math.round(e.total/1024) + ' KB)...');
      }
    };

    xhr.onload = function() {
      otaInProgress = false;
      if (xhr.status === 200) {
        setOtaProgress(100, '✔ Atualização concluída com sucesso! A reiniciar Base...', false);
        otaLog('★ Firmware do Master gravado com 100% de sucesso!', '#10b981');
        otaLog('A Base Station está a reiniciar. A recarregar página em 6 segundos...', '#06b6d4');
        let count = 6;
        const timer = setInterval(() => {
          count--;
          if (count > 0) {
            setOtaProgress(100, 'A reiniciar... (' + count + 's)', false);
          } else {
            clearInterval(timer);
            window.location.reload();
          }
        }, 1000);
        resolve(true);
      } else {
        otaLog('ERRO na gravação do Master Lafvin: ' + xhr.responseText, '#ef4444');
        setOtaProgress(55, 'Falha no Master Lafvin', false);
        resolve(false);
      }
    };

    xhr.onerror = function() {
      otaInProgress = false;
      otaLog('Falha de rede ao gravar Master Lafvin.', '#ef4444');
      resolve(false);
    };

    const formData = new FormData();
    formData.append('file', blob, 'lafvin.bin');
    xhr.send(formData);
  });
}
</script>
"""

BASE_CONFIG_CONTENT = BASE_LORA_CARD + BASE_LCD_CARD + BASE_CONSOLE_CARD + BASE_OTA_CARD

BASE_WIFI_CONTENT = WIFI_CONTENT.replace(
    "Ligue o Rover ao router Wi-Fi do cais ou centro de comando para telemetria em tempo real e acesso local direto.",
    "Ligue a Base Station ao router Wi-Fi local para permitir controlo via browser e telemetria da frota em tempo real."
).replace("Redes Guardadas no Rover", "Redes Guardadas na Base Station")

BASE_SD_CONTENT = SD_CONTENT.replace("Explorador do Cartão MicroSD", "Explorador MicroSD - Base Station").replace("Cartão MicroSD - Rover", "Cartão MicroSD - Base Station").replace("let currentDir = '/';", "let currentDir = '/www/base';")

BASE_MISSION_CONTENT = """
<style>
/* Reset & Container */
.mission-container {
  max-width: 1200px;
  margin: 4px auto 20px auto;
  padding: 0 6px;
}
@media (min-width: 768px) {
  .mission-container {
    padding: 0 16px;
    margin: 12px auto 30px auto;
  }
}

/* Top Bar: Fleet Quick Selector & Mission Status */
.mission-top-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  background: var(--card);
  border: 1px solid var(--card-border);
  padding: 8px 12px;
  border-radius: 12px;
  margin-bottom: 10px;
  box-shadow: var(--card-shadow);
  flex-wrap: wrap;
}
.fleet-scroll {
  display: flex;
  align-items: center;
  gap: 6px;
  overflow-x: auto;
  -webkit-overflow-scrolling: touch;
  scrollbar-width: none;
  overscroll-behavior-x: contain;
  padding: 2px 0;
  flex: 1;
  min-width: 0;
}
.fleet-scroll::-webkit-scrollbar { display: none; }
.fleet-chip {
  padding: 6px 12px;
  border-radius: 999px;
  background: rgba(255,255,255,0.06);
  border: 1px solid var(--card-border);
  color: var(--text);
  font-size: 0.78rem;
  font-weight: 700;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  white-space: nowrap;
  flex-shrink: 0;
  transition: all 0.15s ease;
  min-height: 36px;
  user-select: none;
}
.fleet-chip:active { transform: scale(0.96); }
.fleet-chip.active {
  background: var(--primary);
  color: #0b1329;
  border-color: var(--primary);
  box-shadow: 0 0 10px rgba(6, 182, 212, 0.4);
}
.fleet-chip .dot {
  width: 8px;
  height: 8px;
  border-radius: 50%;
  display: inline-block;
}
.fleet-chip .dot.online { background: var(--green); box-shadow: 0 0 6px var(--green); }
.fleet-chip .dot.offline { background: var(--red); }

.state-pill-btn {
  background: #475569;
  border: 1px solid #94a3b8;
  color: #fff;
  padding: 6px 12px;
  border-radius: 999px;
  font-size: 0.75rem;
  font-weight: 700;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  white-space: nowrap;
  min-height: 36px;
  transition: all 0.15s ease;
}
.state-pill-btn:active { transform: scale(0.96); }

/* Segmented Mobile Tab Bar */
.mission-tabs {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 6px;
  background: rgba(14, 26, 56, 0.95);
  border: 1px solid var(--card-border);
  padding: 4px;
  border-radius: 12px;
  margin-bottom: 12px;
  position: sticky;
  top: 6px;
  z-index: 1050;
  backdrop-filter: blur(12px);
  -webkit-backdrop-filter: blur(12px);
}
.m-tab-btn {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 3px;
  padding: 8px 4px;
  border-radius: 8px;
  border: 1px solid transparent;
  background: transparent;
  color: var(--muted);
  font-size: 0.72rem;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.18s ease;
  min-height: 48px;
  user-select: none;
}
.m-tab-btn i { font-size: 1.15rem; }
.m-tab-btn.active {
  background: rgba(6, 182, 212, 0.18);
  color: var(--primary);
  border-color: var(--primary);
  box-shadow: 0 0 12px rgba(6, 182, 212, 0.25);
}
[data-theme=\"light\"] .mission-tabs {
  background: rgba(255, 255, 255, 0.95);
  border-color: #cbd5e1;
}
[data-theme=\"light\"] .m-tab-btn.active {
  background: rgba(2, 132, 199, 0.15);
  color: #0284c7;
  border-color: #0284c7;
}

/* Tab Panes */
.tab-pane {
  display: none;
}
.tab-pane.active {
  display: block;
  animation: fadeInPane 0.2s ease;
}
@keyframes fadeInPane {
  from { opacity: 0; transform: translateY(4px); }
  to { opacity: 1; transform: translateY(0); }
}

/* MAP SECTION */
.map-hud-bar {
  background: var(--card);
  border: 1px solid var(--card-border);
  border-radius: 10px;
  padding: 6px 10px;
  margin-bottom: 8px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
  overflow-x: auto;
  white-space: nowrap;
}
.map-hud-bar::-webkit-scrollbar { display: none; }
.hud-select {
  width: auto;
  min-width: 86px;
  flex-shrink: 0;
  margin-top: 0;
  background: #090e1a;
  color: var(--primary);
  font-weight: 700;
  border: 1px solid var(--primary);
  border-radius: 6px;
  padding: 4px 8px;
  font-size: 0.78rem;
  outline: none;
}
[data-theme=\"light\"] .hud-select {
  background: #f1f5f9;
}
.hud-pill {
  font-size: 0.72rem;
  padding: 3px 8px;
  border-radius: 999px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  font-weight: 600;
  background: rgba(255,255,255,0.06);
  border: 1px solid rgba(255,255,255,0.1);
  color: var(--text);
}
[data-theme=\"light\"] .hud-pill {
  background: #f1f5f9;
  border-color: #cbd5e1;
  color: #0f172a;
}
.hud-btn {
  background: rgba(6, 182, 212, 0.15);
  color: var(--primary);
  border: 1px solid var(--primary);
  border-radius: 6px;
  padding: 4px 10px;
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  white-space: nowrap;
}
.hud-btn:active { background: var(--primary); color: #04101e; }

.map-wrapper {
  position: relative;
  width: 100%;
}
#fleetMap {
  width: 100%;
  height: calc(100dvh - 280px);
  min-height: 380px;
  max-height: 620px;
  border-radius: 12px;
  border: 1px solid var(--card-border);
  background: #091325;
  position: relative;
  z-index: 10;
}
.map-bottom-bar {
  background: var(--card);
  border: 1px solid var(--card-border);
  border-radius: 10px;
  padding: 8px 10px;
  margin-top: 8px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  flex-wrap: wrap;
}
.coords-text {
  font-family: monospace;
  font-size: 0.75rem;
  line-height: 1.35;
}
.coords-text strong { color: var(--text); }
.map-actions {
  display: flex;
  gap: 6px;
  align-items: center;
}
.btn-action-touch {
  padding: 8px 14px;
  border-radius: 8px;
  font-size: 0.78rem;
  font-weight: 700;
  border: none;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  white-space: nowrap;
  min-height: 42px;
  transition: transform 0.1s ease;
}
.btn-action-touch:active { transform: scale(0.96); }
.btn-goto { background: #0284c7; color: #fff; }
.btn-hold { background: #0f766e; color: #fff; }
.btn-stop { background: #7f1d1d; color: #fca5a5; }

/* Drag Hint & Toast */
.drag-hint-pill {
  position: absolute;
  top: 14px;
  left: 50%;
  transform: translateX(-50%);
  background: rgba(9, 14, 26, 0.95);
  border: 1px solid var(--primary);
  color: #fff;
  padding: 6px 16px;
  border-radius: 999px;
  font-size: 0.75rem;
  font-weight: 700;
  z-index: 1500;
  pointer-events: none;
  display: none;
  box-shadow: 0 4px 16px rgba(0,0,0,0.6);
  white-space: nowrap;
}
.toast-banner {
  position: fixed;
  top: 20px;
  left: 50%;
  transform: translateX(-50%);
  background: #064e3b;
  color: #a7f3d0;
  border: 1px solid #10b981;
  padding: 8px 18px;
  border-radius: 8px;
  font-size: 0.8rem;
  font-weight: 600;
  z-index: 2500;
  display: none;
  box-shadow: 0 6px 20px rgba(0,0,0,0.6);
  text-align: center;
  max-width: 90%;
  animation: fadeInToast 0.25s ease;
}
@keyframes fadeInToast {
  from { opacity: 0; transform: translate(-50%, -10px); }
  to { opacity: 1; transform: translate(-50%, 0); }
}

/* Nautical Markers on Leaflet */
.rover-icon-container {
  position: relative;
  width: 38px;
  height: 38px;
  cursor: grab;
  touch-action: none;
}
.rover-icon-container:active { cursor: grabbing; }
.rover-boat-pin {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  background: #0f1e3d;
  border: 2px solid var(--primary);
  box-shadow: 0 0 10px rgba(6, 182, 212, 0.6);
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  position: relative;
  transition: transform 0.2s ease;
}
.rover-boat-pin.selected {
  border-color: #38bdf8;
  box-shadow: 0 0 14px #38bdf8, inset 0 0 6px #38bdf8;
  transform: scale(1.12);
}
.rover-boat-pin.offline {
  border-color: var(--red);
  box-shadow: 0 0 8px rgba(239, 68, 68, 0.4);
}
.rover-heading-arrow {
  position: absolute;
  top: -7px;
  left: 50%;
  transform-origin: bottom center;
  margin-left: -5px;
  width: 0;
  height: 0;
  border-left: 5px solid transparent;
  border-right: 5px solid transparent;
  border-bottom: 8px solid var(--primary);
  filter: drop-shadow(0 0 4px var(--primary));
  transition: transform 0.3s ease;
}
.rover-code-text {
  font-size: 0.65rem;
  font-weight: 800;
  color: #fff;
  line-height: 1;
}
.rover-status-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--green);
  position: absolute;
  bottom: 2px;
  right: 2px;
}
.rover-status-dot.offline { background: var(--red); }
.target-pin {
  width: 28px;
  height: 28px;
  border-radius: 50%;
  background: rgba(245, 158, 11, 0.3);
  border: 2px dashed #f59e0b;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 0.85rem;
  box-shadow: 0 0 12px rgba(245, 158, 11, 0.7);
  cursor: grab;
  animation: pulseTarget 1.8s infinite;
}
@keyframes pulseTarget {
  0% { transform: scale(0.95); opacity: 0.85; }
  50% { transform: scale(1.15); opacity: 1; }
  100% { transform: scale(0.95); opacity: 0.85; }
}

/* COMMANDS STYLES */
.btn-emergency {
  width: 100%;
  background: linear-gradient(135deg, #b91c1c, #dc2626);
  color: #fff;
  font-size: 1.05rem;
  font-weight: 800;
  padding: 14px;
  border-radius: 10px;
  border: 2px solid #ef4444;
  box-shadow: 0 0 16px rgba(239, 68, 68, 0.4);
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  margin-bottom: 14px;
  letter-spacing: 0.5px;
  min-height: 52px;
  transition: transform 0.15s ease, box-shadow 0.15s ease;
}
.btn-emergency:active { transform: scale(0.98); }
.cmd-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
  gap: 8px;
  margin-top: 10px;
}
.touch-slider-group {
  background: rgba(0,0,0,0.15);
  border: 1px solid var(--card-border);
  padding: 14px;
  border-radius: 10px;
  margin-bottom: 12px;
}
.slider-touch {
  width: 100%;
  -webkit-appearance: none;
  height: 14px;
  background: #0f172a;
  border-radius: 8px;
  outline: none;
  margin: 12px 0;
}
.slider-touch::-webkit-slider-thumb {
  -webkit-appearance: none;
  width: 32px;
  height: 32px;
  border-radius: 50%;
  background: var(--primary);
  cursor: pointer;
  box-shadow: 0 0 10px rgba(6, 182, 212, 0.6);
}

/* BATTERY STYLES */
.bat-circle-container {
  text-align: center;
  padding: 16px 0;
}
.bat-gauge-num {
  font-size: 3.6rem;
  font-weight: 800;
  line-height: 1;
}

/* Modal Backdrop */
.modal-overlay {
  display: none;
  position: fixed;
  top: 0; left: 0; width: 100%; height: 100%;
  background: rgba(0,0,0,0.7);
  z-index: 3000;
  align-items: center;
  justify-content: center;
  padding: 16px;
  backdrop-filter: blur(4px);
}
.modal-content-card {
  background: var(--card);
  border: 1px solid var(--card-border);
  border-radius: 16px;
  padding: 20px;
  max-width: 480px;
  width: 100%;
  box-shadow: 0 10px 25px rgba(0,0,0,0.5);
  animation: modalScale 0.2s ease;
}
@keyframes modalScale {
  from { opacity: 0; transform: scale(0.95); }
  to { opacity: 1; transform: scale(1); }
}

/* Responsive tweaks for phones */
@media (max-width: 640px) {
  .mission-top-bar { flex-direction: column; align-items: stretch; gap: 6px; padding: 8px 10px; }
  .mission-top-meta { width: 100%; justify-content: space-between; }
  .fleet-scroll { width: 100%; flex: none; flex-wrap: wrap; overflow-x: visible; }
  .mission-tabs { grid-template-columns: repeat(4, 1fr); gap: 4px; padding: 3px; }
  .m-tab-btn { font-size: 0.68rem; padding: 6px 2px; min-height: 44px; }
  .m-tab-btn i { font-size: 0.95rem; }
  .map-actions { width: 100%; justify-content: space-between; }
  .btn-action-touch { flex: 1; justify-content: center; }
  #fleetMap { height: calc(100dvh - 300px); min-height: 320px; }
  .badge-hide-mobile { display: none !important; }
}
</style>

<!-- Barra Superior: Seleção Rápida de Bóias & Estado da Base -->
<div class="mission-top-bar">
  <div class="fleet-scroll" id="fleetChipsBar">
    <span class="fleet-chip active" id="chip_1" onclick="changeRover(1)">
      <i class="fa-solid fa-sailboat"></i> R1 <span class="dot online"></span> <b>--%</b>
    </span>
  </div>
  <div class="mission-top-meta" style="display:flex;align-items:center;gap:6px;flex-wrap:wrap;">
    <span class="badge" id="topCircuitBadge" style="background:rgba(6,182,212,0.12);border:1px solid rgba(6,182,212,0.35);color:var(--primary);font-size:0.75rem;text-transform:none;">
      <i class="fa-solid fa-route"></i> <span id="topCircuitText">Percurso de Regata</span>
    </span>
    <span class="badge" id="topTideBadge" onclick="syncBaseNoGoZones()" style="display:none;cursor:pointer;background:rgba(14,165,233,0.14);border:1px solid rgba(14,165,233,0.38);color:#38bdf8;font-size:0.74rem;text-transform:none;" title="Maré e Zonas Interditas (clique para atualizar)">
      🌊 --
    </span>
    <button type="button" class="state-pill-btn" id="stateBadgePill" onclick="toggleStateModal()" title="Toque para mudar o Estado da Base">
      <i class="fa-solid fa-flag"></i> <span id="topStateText">STORAGE</span> <i class="fa-solid fa-chevron-down" style="font-size:0.7rem;margin-left:2px;"></i>
    </button>
  </div>
</div>

<!-- Barra de Abas Tácteis Segmentadas (Otimizada para Telemóvel / Tablet) -->
<div class="mission-tabs">
  <button type="button" class="m-tab-btn active" id="segTab_map" onclick="switchMissionTab('map')">
    <i class="fa-solid fa-location-dot"></i>
    <span>Mapa GPS</span>
  </button>
  <button type="button" class="m-tab-btn" id="segTab_cmd" onclick="switchMissionTab('cmd')">
    <i class="fa-solid fa-gamepad"></i>
    <span>Comandos</span>
  </button>
  <button type="button" class="m-tab-btn" id="segTab_bat" onclick="switchMissionTab('bat')">
    <i class="fa-solid fa-battery-three-quarters"></i>
    <span>Bateria</span>
  </button>
  <button type="button" class="m-tab-btn" id="segTab_setup" onclick="switchMissionTab('setup')">
    <i class="fa-solid fa-sailboat"></i>
    <span>Regata & Bóias</span>
  </button>
</div>

<!-- Alertas de Deriva / Garrar e Recolocação Ativa de Bóia -->
<div id="baseDriftAlertsBar" style="display:none;margin:0 0 10px 0;flex-direction:column;gap:8px;"></div>

<!-- ===================================================================== -->
<!-- TAB 1: MAPA GPS INTERATIVO -->
<!-- ===================================================================== -->
<div class="tab-pane active" id="pane_map">
  <!-- HUD Superior do Mapa -->
  <div class="map-hud-bar">
    <div style="display:flex;align-items:center;gap:6px;">
      <select id="mapRoverSelect" onchange="changeRover(this.value)" class="hud-select">
        <option value="1">R1</option>
      </select>
      <span id="fixStatusBadge" class="hud-pill" style="color:var(--green);border-color:var(--green);">
        ● ONLINE
      </span>
    </div>

    <div style="display:flex;align-items:center;gap:4px;">
      <span class="hud-pill" title="Bateria">
        <i class="fa-solid fa-battery-half" style="color:var(--green);"></i>
        <span id="batVal">--%</span>
      </span>
      <span class="hud-pill" title="Velocidade">
        <i class="fa-solid fa-gauge-high"></i>
        <span id="speedVal">0.0 kn</span>
      </span>
      <span class="hud-pill" title="Rumo Proa & Fonte (BNO055 / GPS)">
        <i class="fa-solid fa-compass" id="headingIcon"></i>
        <span id="headingVal">0°</span>
      </span>
      <span class="hud-pill" id="tiltPill" title="Inclinação BNO055 (Roll / Pitch)" style="display:none;">
        <i class="fa-solid fa-water" style="color:var(--primary);"></i>
        <span id="tiltVal">0°/0°</span>
      </span>
      <span class="hud-pill" title="Sinal LoRa">
        <i class="fa-solid fa-signal"></i>
        <span id="rssiVal">-- dBm</span>
      </span>
    </div>

    <div style="display:flex;align-items:center;gap:4px;">
      <button type="button" onclick="centerMapOnRovers()" class="hud-btn" title="Centrar Mapa">
        <i class="fa-solid fa-crosshairs"></i> Focar
      </button>
      <button type="button" onclick="toggleMapLayer()" class="hud-btn" id="layerBtn" title="Alternar Satélite / Mapa">
        <i class="fa-solid fa-layer-group"></i> Sat
      </button>
    </div>
  </div>

  <!-- Contentor do Mapa com Indicador de Arraste -->
  <div class="map-wrapper">
    <div id="dragHint" class="drag-hint-pill">
      <i class="fa-solid fa-arrows-up-down-left-right"></i> <span id="dragHintText">A arrastar alvo...</span>
    </div>
    <div id="fleetMap"></div>
  </div>

  <!-- Barra Inferior de Coordenadas e Ações Rápidas -->
  <div class="map-bottom-bar">
    <div class="coords-text">
      <div>GPS: <strong id="curCoordTxt">--.------, --.------</strong></div>
      <div style="color:var(--primary);">Alvo: <strong id="tgtCoordTxt">Nenhum alvo definido</strong></div>
    </div>
    <div class="map-actions">
      <button type="button" onclick="sendTargetCommand(6)" class="btn-action-touch btn-goto" id="btnGoTarget" title="Navegar para o alvo">
        <i class="fa-solid fa-paper-plane"></i> Navegar
      </button>
      <button type="button" onclick="sendHoldStation()" class="btn-action-touch btn-hold" title="Manter Posição (Hold Station)">
        <i class="fa-solid fa-anchor"></i> Manter
      </button>
      <button type="button" onclick="sendStopRover()" class="btn-action-touch btn-stop" title="Parar Motores">
        <i class="fa-solid fa-ban"></i> Parar
      </button>
    </div>
  </div>
</div>

<!-- ===================================================================== -->
<!-- TAB 2: COMANDOS & ATUADORES -->
<!-- ===================================================================== -->
<div class="tab-pane" id="pane_cmd">
  <!-- Paragem de Emergência Imediata -->
  <button type="button" onclick="sendEmergencyStop()" class="btn-emergency">
    <i class="fa-solid fa-ban"></i> PARAGEM DE EMERGÊNCIA
  </button>

  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-gamepad"></i> Centro de Comando da Frota</span>
      <div style="display:flex;align-items:center;gap:6px;">
        <label class="stat-label" style="margin:0;">Alvo:</label>
        <select id="targetRoverSelect" onchange="changeRover(this.value)" class="hud-select">
          <option value="1">Rover-1</option>
        </select>
      </div>
    </div>

    <div class="grid-4">
      <div class="stat-box">
        <div class="stat-label">Modo Motor</div>
        <div class="stat-value" id="curMotor" style="color:var(--yellow);font-size:1.1rem;">idle</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Estado Âncora</div>
        <div class="stat-value" id="curAnchor" style="color:var(--primary);font-size:1.1rem;">retracted</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Profundidade</div>
        <div class="stat-value" id="curDepth">0.0 m</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Sinal LoRa</div>
        <div class="stat-value" id="curRssi" style="color:var(--green);">0 dBm</div>
      </div>
    </div>

    <!-- Telemetria de Deriva & Vigia de Âncora -->
    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(160px,1fr));gap:10px;margin-top:10px;">
      <div class="stat-box">
        <div class="stat-label">Deriva Atual</div>
        <div class="stat-value" id="curDrift" style="color:var(--green);font-size:1.05rem;">0.0 m</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Direção / Raio Vigia</div>
        <div class="stat-value" id="curDriftMeta" style="color:var(--primary);font-size:1.0rem;">--° / 18m</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Recolocação</div>
        <div class="stat-value" id="curReposState" style="color:var(--muted);font-size:0.95rem;">Normal</div>
      </div>
    </div>

    <!-- Bússola Visual (Rosa dos Ventos) + Esferas Inclinómetro Todo-Terreno (Roll & Pitch) -->
    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:14px;margin-top:14px;">
      <!-- Card Rosa dos Ventos (Igual à Configuração do Rover) -->
      <div style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:14px;display:flex;align-items:center;justify-content:space-around;gap:14px;">
        <div style="position:relative;width:110px;height:110px;border-radius:50%;border:2px solid #0284c7;background:#090d16;display:flex;align-items:center;justify-content:center;box-shadow:inset 0 0 15px rgba(6,182,212,0.2);flex-shrink:0;">
          <span style="position:absolute;top:4px;font-size:0.7rem;font-weight:800;color:#ef4444;">N</span>
          <span style="position:absolute;bottom:4px;font-size:0.65rem;font-weight:700;color:#64748b;">S</span>
          <span style="position:absolute;right:6px;font-size:0.65rem;font-weight:700;color:#64748b;">E</span>
          <span style="position:absolute;left:6px;font-size:0.65rem;font-weight:700;color:#64748b;">O</span>
          <div id="baseCmpNeedle" style="width:100%;height:100%;position:absolute;top:0;left:0;transition:transform 0.25s ease-out;transform:rotate(0deg);">
            <div style="width:0;height:0;border-left:6px solid transparent;border-right:6px solid transparent;border-bottom:36px solid #ef4444;margin:16px auto 0;"></div>
            <div style="width:0;height:0;border-left:6px solid transparent;border-right:6px solid transparent;border-top:36px solid #38bdf8;margin:0 auto;"></div>
          </div>
          <div style="width:10px;height:10px;border-radius:50%;background:#f8fafc;z-index:2;border:2px solid #090d16;"></div>
        </div>
        <div style="flex:1;">
          <div class="stat-label">Rumo Proa (Calibrado)</div>
          <div style="display:flex;align-items:baseline;gap:8px;">
            <span id="curCompass" style="font-size:1.85rem;font-weight:800;color:var(--primary);">0.0°</span>
            <span id="baseCmpCardDir" style="font-size:0.95rem;font-weight:700;color:var(--yellow);">N</span>
          </div>
          <div style="font-size:0.78rem;color:var(--muted);margin-top:4px;">
            Fonte Ativa: <strong id="baseCmpSource" style="color:#38bdf8;">GPS COG</strong>
          </div>
          <div style="font-size:0.78rem;color:var(--muted);margin-top:2px;">
            Calibração NDOF: <strong id="curCompassCal" style="color:var(--green);">OFFLINE</strong>
          </div>
        </div>
      </div>

      <!-- Esferas Inclinómetro Todo-Terreno (Roll & Pitch) -->
      <div style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:12px;display:grid;grid-template-columns:1fr 1fr;gap:12px;align-items:center;">
        <!-- Esfera Roll (Adornamento Lateral) -->
        <div style="background:#090d16;border:1px solid #1e293b;border-radius:10px;padding:10px 8px;display:flex;flex-direction:column;align-items:center;gap:6px;">
          <div class="stat-label" style="font-size:0.68rem;letter-spacing:0.04em;">ROLL (LATERAL)</div>
          <div style="position:relative;width:94px;height:94px;border-radius:50%;border:2px solid #0284c7;background:#090d16;overflow:hidden;box-shadow:inset 0 0 14px rgba(0,0,0,0.9),0 0 10px rgba(56,189,248,0.15);display:flex;align-items:center;justify-content:center;">
            <div id="baseRollSphere" style="position:absolute;width:130%;height:130%;transition:transform 0.25s ease-out;transform:rotate(0deg);display:flex;align-items:center;justify-content:center;">
              <div style="position:absolute;inset:0;background:linear-gradient(180deg,rgba(2,132,199,0.35) 0%,rgba(56,189,248,0.15) 50%,rgba(180,83,9,0.35) 50%,rgba(120,53,15,0.55) 100%);"></div>
              <div style="position:absolute;left:0;right:0;top:50%;height:2px;background:#38bdf8;box-shadow:0 0 6px #38bdf8;"></div>
              <svg viewBox="0 0 64 64" style="width:54px;height:54px;position:relative;z-index:2;filter:drop-shadow(0 2px 3px rgba(0,0,0,0.8));">
                <path d="M14 36 L50 36 L44 44 L20 44 Z" fill="#38bdf8" stroke="#f8fafc" stroke-width="1.5"/>
                <rect x="24" y="26" width="16" height="10" rx="2" fill="#0284c7" stroke="#f8fafc" stroke-width="1.2"/>
                <line x1="32" y1="16" x2="32" y2="26" stroke="#facc15" stroke-width="2" stroke-linecap="round"/>
                <circle cx="32" cy="15" r="2.5" fill="#ef4444"/>
              </svg>
            </div>
            <div style="position:absolute;inset:4px;border-radius:50%;border:1px dashed rgba(148,163,184,0.3);pointer-events:none;z-index:3;"></div>
            <div style="position:absolute;left:6px;right:6px;top:50%;border-top:1px dotted rgba(248,250,252,0.35);pointer-events:none;z-index:3;"></div>
            <span style="position:absolute;top:3px;font-size:0.55rem;font-weight:700;color:#94a3b8;z-index:3;">0°</span>
            <span style="position:absolute;left:4px;top:22px;font-size:0.5rem;color:#64748b;z-index:3;">-30°</span>
            <span style="position:absolute;right:4px;top:22px;font-size:0.5rem;color:#64748b;z-index:3;">+30°</span>
            <div style="position:absolute;inset:0;border-radius:50%;background:radial-gradient(circle at 30% 25%,rgba(255,255,255,0.16) 0%,rgba(255,255,255,0) 55%);pointer-events:none;z-index:4;"></div>
          </div>
          <div class="stat-value" id="baseRollVal" style="font-size:1.15rem;color:#38bdf8;font-weight:800;">0.0°</div>
        </div>

        <!-- Esfera Pitch (Arfagem Longitudinal) -->
        <div style="background:#090d16;border:1px solid #1e293b;border-radius:10px;padding:10px 8px;display:flex;flex-direction:column;align-items:center;gap:6px;">
          <div class="stat-label" style="font-size:0.68rem;letter-spacing:0.04em;">PITCH (LONGIT.)</div>
          <div style="position:relative;width:94px;height:94px;border-radius:50%;border:2px solid #8b5cf6;background:#090d16;overflow:hidden;box-shadow:inset 0 0 14px rgba(0,0,0,0.9),0 0 10px rgba(167,139,250,0.15);display:flex;align-items:center;justify-content:center;">
            <div id="basePitchSphere" style="position:absolute;width:130%;height:130%;transition:transform 0.25s ease-out;transform:rotate(0deg);display:flex;align-items:center;justify-content:center;">
              <div style="position:absolute;inset:0;background:linear-gradient(180deg,rgba(109,40,217,0.32) 0%,rgba(167,139,250,0.14) 50%,rgba(180,83,9,0.35) 50%,rgba(120,53,15,0.55) 100%);"></div>
              <div style="position:absolute;left:0;right:0;top:50%;height:2px;background:#a78bfa;box-shadow:0 0 6px #a78bfa;"></div>
              <svg viewBox="0 0 64 64" style="width:54px;height:54px;position:relative;z-index:2;filter:drop-shadow(0 2px 3px rgba(0,0,0,0.8));">
                <path d="M10 35 L54 33 L46 43 L14 43 Z" fill="#a78bfa" stroke="#f8fafc" stroke-width="1.5"/>
                <polygon points="24,34 38,34 35,25 26,25" fill="#7c3aed" stroke="#f8fafc" stroke-width="1.2"/>
                <line x1="33" y1="17" x2="33" y2="25" stroke="#facc15" stroke-width="2" stroke-linecap="round"/>
              </svg>
            </div>
            <div style="position:absolute;inset:4px;border-radius:50%;border:1px dashed rgba(148,163,184,0.3);pointer-events:none;z-index:3;"></div>
            <div style="position:absolute;left:6px;right:6px;top:50%;border-top:1px dotted rgba(248,250,252,0.35);pointer-events:none;z-index:3;"></div>
            <span style="position:absolute;top:3px;font-size:0.55rem;font-weight:700;color:#94a3b8;z-index:3;">0°</span>
            <span style="position:absolute;left:4px;top:22px;font-size:0.5rem;color:#64748b;z-index:3;">-30°</span>
            <span style="position:absolute;right:4px;top:22px;font-size:0.5rem;color:#64748b;z-index:3;">+30°</span>
            <div style="position:absolute;inset:0;border-radius:50%;background:radial-gradient(circle at 30% 25%,rgba(255,255,255,0.16) 0%,rgba(255,255,255,0) 55%);pointer-events:none;z-index:4;"></div>
          </div>
          <div class="stat-value" id="basePitchVal" style="font-size:1.15rem;color:#a78bfa;font-weight:800;">0.0°</div>
        </div>
      </div>
    </div>
  </div>

  <!-- Modos de Navegação e Segurança -->
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-compass"></i> Modos de Navegação & Segurança</span>
      <span id="cmdHomeBadge" class="badge" style="background:rgba(100,116,139,0.25);color:var(--muted);border:1px solid var(--card-border);font-size:0.7rem;">HOME RTL: --</span>
    </div>
    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(140px,1fr));gap:8px;">
      <button type="button" onclick="sendAction(2)" class="btn" style="background:#475569;color:#fff;padding:12px 10px;">
        <i class="fa-solid fa-pause"></i> IDLE / Parar
      </button>
      <button type="button" onclick="sendAction(1)" class="btn" style="background:#0284c7;color:#fff;padding:12px 10px;">
        <i class="fa-solid fa-location-crosshairs"></i> Hold Station
      </button>
      <button type="button" onclick="sendAction(7)" class="btn" style="background:#7c3aed;color:#fff;padding:12px 10px;">
        <i class="fa-solid fa-house"></i> RTL (Regresso)
      </button>
      <button type="button" onclick="sendAction(19)" class="btn" style="background:#0d9488;color:#fff;padding:12px 10px;">
        <i class="fa-solid fa-house-flag"></i> Definir Home (RTL)
      </button>
      <button type="button" onclick="sendAction(10)" class="btn btn-secondary" style="padding:12px 10px;">
        <i class="fa-solid fa-gamepad"></i> Modo Manual
      </button>
      <button type="button" onclick="sendAction(8)" class="btn" style="background:var(--yellow);color:#0f172a;padding:12px 10px;">
        <i class="fa-solid fa-bell"></i> Alarme / Strobe
      </button>
    </div>
  </div>

  <!-- Animação e Sinalização Náutica do Rover por Modo de Operação (0 a 6) -->
  <div class="card" style="border:1px solid #7e22ce;" id="missionRoverLedAnimsCard">
    <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
      <span><i class="fa-solid fa-wand-magic-sparkles" style="color:#a855f7;"></i> Animação e Sinalização Náutica nos Rovers por Modo (0 a 6)</span>
      <span class="badge" style="background:#3b0764;color:#e9d5ff;border:1px solid #7e22ce;">SELEÇÃO SIMPLES OU COMBINADA</span>
    </div>
    <p style="color:var(--muted);font-size:0.82rem;margin-bottom:12px;">
      Defina qual a animação náutica (ou combinação de animações, ex.: <strong>NAV BB/EB + Strobe</strong> ou <strong>Boia Regata + Strobe</strong>) que o Rover executa automaticamente em cada modo de operação (0=IDLE a 6=FAILSAFE).
    </p>
    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(275px,1fr));gap:10px;margin-bottom:12px;" id="missionRoverLedModeGrid"></div>
    <div style="display:flex;flex-wrap:wrap;gap:8px;">
      <button type="button" onclick="sendMissionRoverLedAnims(false)" class="btn btn-primary" style="flex:1;min-width:200px;background:#7e22ce;color:#fff;">
        <i class="fa-solid fa-satellite-dish"></i> Definir no Rover Selecionado (LoRa)
      </button>
      <button type="button" onclick="sendMissionRoverLedAnims(true)" class="btn btn-primary" style="flex:1;min-width:200px;background:#0284c7;color:#fff;">
        <i class="fa-solid fa-tower-broadcast"></i> Definir em TODOS os Rovers (Frota)
      </button>
      <button type="button" onclick="resetMissionRoverLedAnims()" class="btn btn-secondary">
        <i class="fa-solid fa-rotate-left"></i> Repor Padrão Náutico
      </button>
    </div>
  </div>

  <!-- Guincho da Âncora -->
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-anchor"></i> Guincho da Âncora & Travão</span>
    </div>
    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(140px,1fr));gap:8px;">
      <button type="button" onclick="sendAction(3)" class="btn btn-primary" style="padding:12px 10px;">
        <i class="fa-solid fa-arrow-down"></i> Lançar Âncora
      </button>
      <button type="button" onclick="sendAction(17)" class="btn btn-secondary" style="background:#d97706;color:#fff;padding:12px 10px;">
        <i class="fa-solid fa-lock-open"></i> Libertar
      </button>
      <button type="button" onclick="sendAction(16)" class="btn btn-primary" style="background:#059669;color:#fff;padding:12px 10px;">
        <i class="fa-solid fa-lock"></i> Trancar
      </button>
      <button type="button" onclick="sendAction(4)" class="btn btn-primary" style="padding:12px 10px;">
        <i class="fa-solid fa-arrow-up"></i> Recolher Âncora
      </button>
      <button type="button" onclick="sendAction(5)" class="btn btn-secondary" style="padding:12px 10px;">
        <i class="fa-solid fa-stop"></i> Parar Guincho
      </button>
    </div>
  </div>

  <!-- Propulsão ESC & Leme -->
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-fan"></i> Propulsão ESC & Leme de Direção</span>
    </div>
    
    <div class="touch-slider-group">
      <div style="display:flex;justify-content:space-between;align-items:center;">
        <span class="stat-label">Aceleração ESC:</span>
        <strong id="thrVal" style="font-size:1.15rem;color:var(--primary);">0%</strong>
      </div>
      <input type="range" id="throttleSlider" min="-100" max="100" value="0" class="slider-touch" oninput="updateSliders()" onchange="sendActuators()">
      <div style="display:flex;gap:6px;flex-wrap:wrap;margin-top:8px;">
        <button type="button" onclick="setThrottle(0)" class="btn btn-secondary" style="flex:1;min-height:38px;">Stop (0%)</button>
        <button type="button" onclick="setThrottle(25)" class="btn btn-secondary" style="flex:1;min-height:38px;">+25%</button>
        <button type="button" onclick="setThrottle(50)" class="btn btn-secondary" style="flex:1;min-height:38px;">+50%</button>
        <button type="button" onclick="setThrottle(100)" class="btn btn-primary" style="flex:1;min-height:38px;">+100%</button>
        <button type="button" onclick="setThrottle(-50)" class="btn btn-secondary" style="flex:1;min-height:38px;">-50% Ré</button>
      </div>
    </div>

    <div class="touch-slider-group">
      <div style="display:flex;justify-content:space-between;align-items:center;">
        <span class="stat-label">Ângulo do Leme:</span>
        <strong id="rudVal" style="font-size:1.15rem;color:var(--primary);">0%</strong>
      </div>
      <input type="range" id="rudderSlider" min="-100" max="100" value="0" class="slider-touch" oninput="updateSliders()" onchange="sendActuators()">
      <div style="display:flex;gap:6px;flex-wrap:wrap;margin-top:8px;">
        <button type="button" onclick="setRudder(-75)" class="btn btn-secondary" style="flex:1;min-height:38px;">⬅ Bombordo (-75%)</button>
        <button type="button" onclick="setRudder(0)" class="btn btn-secondary" style="flex:1;min-height:38px;">Centro (0%)</button>
        <button type="button" onclick="setRudder(75)" class="btn btn-secondary" style="flex:1;min-height:38px;">Estibordo (+75%) ➡</button>
      </div>
    </div>
  </div>
</div>

<!-- ===================================================================== -->
<!-- TAB 3: BATERIA FROTA -->
<!-- ===================================================================== -->
<div class="tab-pane" id="pane_bat">
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-battery-full"></i> Telemetria de Bateria LiPo 4S da Frota</span>
      <div style="display:flex;align-items:center;gap:6px;">
        <label class="stat-label" style="margin:0;">Rover:</label>
        <select id="batRoverSelect" onchange="changeRover(this.value)" class="hud-select">
          <option value="1">Rover-1</option>
        </select>
      </div>
    </div>

    <div class="bat-circle-container">
      <div id="batPct" class="bat-gauge-num" style="color:var(--green);">0%</div>
      <div class="progress-bg" style="max-width:380px;margin:10px auto;height:18px;">
        <div id="batBar" class="progress-bar" style="width:0%;background:var(--green);"></div>
      </div>
    </div>

    <div class="grid-4">
      <div class="stat-box">
        <div class="stat-label">Tensão Total (Pack)</div>
        <div class="stat-value" id="vTotVal">0.00 V</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Média por Célula</div>
        <div class="stat-value" id="vCellVal" style="color:var(--primary);">0.00 V/cel</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Química</div>
        <div class="stat-value">LiPo 4S</div>
      </div>
      <div class="stat-box">
        <div class="stat-label">Estado Pack</div>
        <div class="stat-value" id="batHealth" style="color:var(--green);">NORMAL</div>
      </div>
    </div>

    <div style="margin-top:20px;">
      <div class="stat-label" style="margin-bottom:8px;">Distribuição Estimada de Tensão por Célula (LiPo 4S):</div>
      <div class="grid-4">
        <div class="stat-box" style="text-align:center;">
          <div class="stat-label">Célula 1</div>
          <div class="stat-value cell-v" id="cell1Val" style="font-size:1.15rem;color:var(--primary);">0.00 V</div>
        </div>
        <div class="stat-box" style="text-align:center;">
          <div class="stat-label">Célula 2</div>
          <div class="stat-value cell-v" id="cell2Val" style="font-size:1.15rem;color:var(--primary);">0.00 V</div>
        </div>
        <div class="stat-box" style="text-align:center;">
          <div class="stat-label">Célula 3</div>
          <div class="stat-value cell-v" id="cell3Val" style="font-size:1.15rem;color:var(--primary);">0.00 V</div>
        </div>
        <div class="stat-box" style="text-align:center;">
          <div class="stat-label">Célula 4</div>
          <div class="stat-value cell-v" id="cell4Val" style="font-size:1.15rem;color:var(--primary);">0.00 V</div>
        </div>
      </div>
    </div>
  </div>

  <!-- Resumo da Frota Inteira -->
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-list-check"></i> Resumo de Energia de Toda a Frota</span>
    </div>
    <div id="fleetBatteryList" style="display:flex;flex-direction:column;gap:8px;">
      <div style="color:var(--muted);text-align:center;padding:12px;">A carregar dados da frota...</div>
    </div>
  </div>
</div>

<!-- ===================================================================== -->
<!-- TAB 4: GESTÃO DA PROVA & BÓIAS -->
<!-- ===================================================================== -->
<div class="tab-pane" id="pane_setup">
  <!-- Estado Operacional da Base Station -->
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-flag-checkered"></i> Estado de Operação da Estação Base</span>
      <span id="badgeState" class="badge" style="background:#64748b;color:#fff;font-size:0.85rem;padding:6px 14px;">
        STORAGE - Not in use
      </span>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:12px;">
      Selecione o estado operacional da Estação Base para a missão atual:
    </p>

    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:10px;">
      <button type="button" onclick="setState('STORAGE')" id="btnStateSTORAGE" class="btn" style="display:flex;flex-direction:column;align-items:flex-start;padding:12px;background:rgba(255,255,255,0.05);color:#fff;border:1px solid var(--card-border);">
        <span style="font-size:1rem;font-weight:700;"><i class="fa-solid fa-box-archive"></i> Storage</span>
        <span style="font-size:0.75rem;color:var(--muted);margin-top:2px;">Not in use (Standby)</span>
      </button>

      <button type="button" onclick="setState('WAITING_ROVERS')" id="btnStateWAITING_ROVERS" class="btn" style="display:flex;flex-direction:column;align-items:flex-start;padding:12px;background:rgba(255,255,255,0.05);color:#fff;border:1px solid var(--card-border);">
        <span style="font-size:1rem;font-weight:700;"><i class="fa-solid fa-hourglass-half"></i> Waiting Rover List</span>
        <span style="font-size:0.75rem;color:var(--muted);margin-top:2px;">Connected and waiting</span>
      </button>

      <button type="button" onclick="setState('IDLE')" id="btnStateIDLE" class="btn" style="display:flex;flex-direction:column;align-items:flex-start;padding:12px;background:rgba(255,255,255,0.05);color:#fff;border:1px solid var(--card-border);">
        <span style="font-size:1rem;font-weight:700;"><i class="fa-solid fa-anchor"></i> Idle</span>
        <span style="font-size:0.75rem;color:var(--muted);margin-top:2px;">Rover list ready</span>
      </button>

      <button type="button" onclick="setState('GO')" id="btnStateGO" class="btn" style="display:flex;flex-direction:column;align-items:flex-start;padding:12px;background:rgba(255,255,255,0.05);color:#fff;border:1px solid var(--card-border);">
        <span style="font-size:1rem;font-weight:700;"><i class="fa-solid fa-rocket"></i> Go</span>
        <span style="font-size:0.75rem;color:var(--muted);margin-top:2px;">In mission (Ativo)</span>
      </button>

      <button type="button" onclick="sendAllRtl()" id="btnStateRTL_ALL" class="btn" style="display:flex;flex-direction:column;align-items:flex-start;padding:12px;background:rgba(124,58,237,0.22);color:#fff;border:1px solid #8b5cf6;">
        <span style="font-size:1rem;font-weight:700;"><i class="fa-solid fa-house"></i> Return Home</span>
        <span style="font-size:0.75rem;color:#ddd6fe;margin-top:2px;">Recolher todas as bóias (RTL)</span>
      </button>
    </div>
  </div>

  <!-- Dados da Regata -->
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-sailboat"></i> Dados do Circuito / Regata</span>
      <span id="circuitIdBadge" class="badge" style="background:rgba(6,182,212,0.15);color:var(--primary);font-size:0.75rem;">Circuito Local</span>
    </div>
    <div class="grid-2">
      <div class="form-group">
        <label class="stat-label">ID da Regata / Circuito</label>
        <input type="text" id="raceIdInput" placeholder="ex: CIRCUITO-1">
      </div>
      <div class="form-group">
        <label class="stat-label">Nome do Circuito / Missão</label>
        <input type="text" id="missionNameInput" placeholder="ex: Circuito Slalom 4 Boias - Alcochete">
      </div>
    </div>
  </div>

  <!-- Lista de Bóias da Missão -->
  <div class="card">
    <div class="card-title">
      <span><i class="fa-solid fa-satellite-dish"></i> Lista de Bóias da Missão (MicroSD)</span>
      <span style="font-size:0.78rem;color:var(--muted);font-weight:normal;">/config/rovers.json</span>
    </div>

    <div style="overflow-x:auto;">
      <table id="roversTable">
        <thead>
          <tr>
            <th>ID</th>
            <th>Nome</th>
            <th>MAC Address</th>
            <th>Função (Role)</th>
            <th>Rondagem / LED</th>
            <th>Coord. Alvo (Lat, Lng)</th>
            <th>Status LoRa / Bat / Âncora</th>
            <th>Ações</th>
          </tr>
        </thead>
        <tbody id="roversTbody">
          <tr><td colspan="8" style="text-align:center;color:var(--muted);">A carregar lista de bóias...</td></tr>
        </tbody>
      </table>
    </div>

    <div style="display:flex;gap:8px;margin-top:16px;flex-wrap:wrap;">
      <button type="button" onclick="addRow()" class="btn btn-secondary"><i class="fa-solid fa-plus"></i> Adicionar Bóia</button>
      <button type="button" onclick="saveRovers()" class="btn btn-primary" style="padding:10px 20px;"><i class="fa-solid fa-floppy-disk"></i> Guardar Lista no MicroSD</button>
      <button type="button" onclick="removeSelectedRover()" class="btn btn-danger"><i class="fa-solid fa-trash-can"></i> Remover Rover Selecionado</button>
      <button type="button" onclick="clearRovers()" class="btn btn-danger" style="background:#78350f;"><i class="fa-solid fa-rotate-left"></i> Limpar Lista</button>
    </div>
  </div>
</div>

<!-- ===================================================================== -->
<!-- MODAL DE SELEÇÃO RÁPIDA DE ESTADO -->
<!-- ===================================================================== -->
<div class="modal-overlay" id="stateModal" onclick="if(event.target===this)toggleStateModal()">
  <div class="modal-content-card">
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:14px;">
      <h3 style="margin:0;font-size:1.1rem;"><i class="fa-solid fa-flag"></i> Mudar Estado Operacional</h3>
      <button type="button" onclick="toggleStateModal()" class="btn btn-secondary" style="padding:4px 8px;font-size:0.8rem;">✕</button>
    </div>
    <div style="display:flex;flex-direction:column;gap:8px;">
      <button type="button" onclick="setState('STORAGE')" class="btn" style="background:#475569;color:#fff;justify-content:flex-start;padding:12px;">
        <i class="fa-solid fa-box-archive"></i> <strong>STORAGE</strong> &mdash; Not in use (Standby)
      </button>
      <button type="button" onclick="setState('WAITING_ROVERS')" class="btn" style="background:#b45309;color:#fff;justify-content:flex-start;padding:12px;">
        <i class="fa-solid fa-hourglass-half"></i> <strong>WAITING_ROVERS</strong> &mdash; Connected and waiting
      </button>
      <button type="button" onclick="setState('IDLE')" class="btn" style="background:#0e7490;color:#fff;justify-content:flex-start;padding:12px;">
        <i class="fa-solid fa-anchor"></i> <strong>IDLE</strong> &mdash; Rover list ready
      </button>
      <button type="button" onclick="setState('GO')" class="btn" style="background:#047857;color:#fff;justify-content:flex-start;padding:12px;">
        <i class="fa-solid fa-rocket"></i> <strong>GO</strong> &mdash; In mission (Ativo)
      </button>
      <button type="button" onclick="sendAllRtl()" class="btn" style="background:#6d28d9;color:#fff;justify-content:flex-start;padding:12px;">
        <i class="fa-solid fa-house"></i> <strong>RETURN HOME</strong> &mdash; Recolher todas as bóias (RTL)
      </button>
    </div>
  </div>
</div>

<!-- Banner Toast de Notificação -->
<div id="toastBanner" class="toast-banner">
  <i class="fa-solid fa-satellite-dish"></i> <span id="toastMsg">Notificação</span>
</div>

<!-- ===================================================================== -->
<!-- SCRIPTS DA PÁGINA UNIFICADA DE MISSÃO -->
<!-- ===================================================================== -->
<script>
// --- ESTADO GLOBAL ---
let selectedRoverId = 1;
let currentRoversData = [];
let currentCircuitBuoys = [];
let currentMissionData = null;
const rolesList = [
  { val: 'start', label: 'Largada (start)' },
  { val: 'mark', label: 'Marcação (mark)' },
  { val: 'finish', label: 'Meta (finish)' },
  { val: 'gate', label: 'Porta (gate)' }
];
const roundingsList = [
  { val: 'port', label: 'Bombordo BB (port)' },
  { val: 'starboard', label: 'Estibordo EB (starboard)' },
  { val: 'gate', label: 'Gate / Linha (gate)' },
  { val: 'none', label: 'Livre (none)' }
];

function getBuoyVisualInfo(role, rounding) {
  const r = (role || 'mark').toLowerCase();
  const rnd = (rounding || 'none').toLowerCase();
  if (r.includes('start') || r.includes('largada')) {
    return { color: '#f59e0b', border: '#fef08a', rolePt: 'Largada', rndPt: 'Gate / Linha', ledPt: 'LED Amarelo (Largada)' };
  }
  if (r.includes('finish') || r.includes('meta') || r.includes('chegada')) {
    return { color: '#3b82f6', border: '#93c5fd', rolePt: 'Meta', rndPt: 'Gate / Linha', ledPt: 'LED Azul (Meta)' };
  }
  if (rnd.includes('port') || rnd.includes('bombordo') || rnd === 'bb') {
    return { color: '#ef4444', border: '#fca5a5', rolePt: (r === 'gate' ? 'Porta' : 'Marcação'), rndPt: 'Bombordo (BB)', ledPt: 'LED Vermelho (BB)' };
  }
  if (rnd.includes('starboard') || rnd.includes('estibordo') || rnd === 'eb') {
    return { color: '#22c55e', border: '#86efac', rolePt: (r === 'gate' ? 'Porta' : 'Marcação'), rndPt: 'Estibordo (EB)', ledPt: 'LED Verde (EB)' };
  }
  if (r.includes('gate') || r.includes('porta') || rnd === 'gate') {
    return { color: '#a855f7', border: '#d8b4fe', rolePt: 'Porta', rndPt: 'Gate / Linha', ledPt: 'LED Vermelho+Verde (Porta)' };
  }
  return { color: '#64748b', border: '#cbd5e1', rolePt: 'Marcação', rndPt: 'Livre', ledPt: 'LED Standby' };
}

// Estado do Mapa Leaflet
let map = null;
let osmLayer = null;
let satLayer = null;
let isSat = false;
let isDragging = false;
let roverMarkers = {};
let targetMarkers = {};
let targetLines = {};
let circuitBuoyMarkers = {};
let circuitCourseLine = null;
let hasCenteredInitial = false;
let noGoLayerGroup = null;
let lastNoGoRev = -1;
let noGoZonesCache = [];
let roverRouteLines = {};
let roverRouteWps = {};
let watchCircles = {};
let lastAlertSig = '';

// --- GESTÃO DE ABAS / TABS ---
function switchMissionTab(tabId) {
  const tabs = ['map', 'cmd', 'bat', 'setup'];
  tabs.forEach(t => {
    const pane = document.getElementById('pane_' + t);
    const btn = document.getElementById('segTab_' + t);
    if (pane) pane.classList.toggle('active', t === tabId);
    if (btn) btn.classList.toggle('active', t === tabId);
  });

  // Atualiza hash na URL para permitir bookmark direto (#map, #cmd, #bat, #setup)
  try {
    history.replaceState(null, '', '#' + tabId);
  } catch(e) {}

  if (tabId === 'map') {
    if (!map) {
      initMap();
    } else {
      map.invalidateSize();
      setTimeout(() => { if (map) map.invalidateSize(); }, 150);
    }
  }
}

// --- MODAL DE ESTADO ---
function toggleStateModal() {
  const m = document.getElementById('stateModal');
  if (!m) return;
  m.style.display = (m.style.display === 'flex') ? 'none' : 'flex';
}

function updateStateButtons(st) {
  const badge = document.getElementById('badgeState');
  const topText = document.getElementById('topStateText');
  const topPill = document.getElementById('stateBadgePill');
  const btnIds = ['STORAGE', 'WAITING_ROVERS', 'IDLE', 'GO'];
  const colors = {
    'STORAGE': { bg: '#475569', border: '#94a3b8', desc: 'Not in use (Standby)' },
    'WAITING_ROVERS': { bg: '#b45309', border: '#f59e0b', desc: 'Connected and waiting' },
    'IDLE': { bg: '#0e7490', border: '#06b6d4', desc: 'Rover list ready' },
    'GO': { bg: '#047857', border: '#10b981', desc: 'In mission (Ativo)' }
  };
  const c = colors[st] || colors['STORAGE'];

  if (badge) {
    badge.style.background = c.border;
    badge.innerText = st + ' - ' + c.desc;
  }
  if (topText) topText.innerText = st;
  if (topPill) {
    topPill.style.background = c.bg;
    topPill.style.borderColor = c.border;
  }

  btnIds.forEach(id => {
    const btn = document.getElementById('btnState' + id);
    if (btn) {
      if (id === st) {
        btn.style.background = c.bg;
        btn.style.border = '2px solid ' + c.border;
      } else {
        btn.style.background = 'rgba(255,255,255,0.05)';
        btn.style.border = '1px solid var(--card-border)';
      }
    }
  });
}

function setState(st) {
  fetch('/api/mission/state', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ state: st })
  })
  .then(r => r.json())
  .then(res => {
    if (res.status === 'ok') {
      updateStateButtons(res.operation_state);
      const m = document.getElementById('stateModal');
      if (m) m.style.display = 'none';
      showToast('Estado da Base alterado para: ' + res.operation_state);
      loadAllData();
    }
  });
}

// --- SELEÇÃO DE ROVER ---
function changeRover(id) {
  selectedRoverId = parseInt(id);

  ['mapRoverSelect', 'targetRoverSelect', 'batRoverSelect'].forEach(selId => {
    const el = document.getElementById(selId);
    if (el) el.value = selectedRoverId;
  });

  document.querySelectorAll('.fleet-chip').forEach(el => {
    el.classList.toggle('active', el.id === 'chip_' + selectedRoverId);
  });

  fetch('/api/select_rover', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ rover_id: selectedRoverId })
  }).then(() => loadAllData(true));
}

// --- COMANDOS & ATUADORES ---
let _baseSliderTimer = null;
function updateSliders() {
  const thr = document.getElementById('throttleSlider');
  const rud = document.getElementById('rudderSlider');
  if (thr) document.getElementById('thrVal').innerText = thr.value + '%';
  if (rud) document.getElementById('rudVal').innerText = rud.value + '%';
  if (_baseSliderTimer) clearTimeout(_baseSliderTimer);
  _baseSliderTimer = setTimeout(() => { sendActuators(); }, 120);
}

function setThrottle(v) {
  const thr = document.getElementById('throttleSlider');
  if (thr) thr.value = v;
  updateSliders();
  sendActuators();
}

function setRudder(v) {
  const rud = document.getElementById('rudderSlider');
  if (rud) rud.value = v;
  updateSliders();
  sendActuators();
}

function sendActuators() {
  const t = parseInt(document.getElementById('throttleSlider')?.value || 0);
  const r = parseInt(document.getElementById('rudderSlider')?.value || 0);
  fetch('/api/control/actuator', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({rover_id: selectedRoverId, throttle: t, rudder: r})
  });
}

function sendAction(a) {
  if (_baseSliderTimer) {
    clearTimeout(_baseSliderTimer);
    _baseSliderTimer = null;
  }
  if ([1, 2, 3, 4, 7, 10].includes(a)) {
    const thr = document.getElementById('throttleSlider');
    const rud = document.getElementById('rudderSlider');
    if (thr) thr.value = 0;
    if (rud) rud.value = 0;
    const tv = document.getElementById('thrVal');
    const rv = document.getElementById('rudVal');
    if (tv) tv.innerText = '0%';
    if (rv) rv.innerText = '0%';
  }
  fetch('/api/control/action', {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({action: a, rover_id: selectedRoverId})
  }).then(r => r.json()).then(res => {
    showToast(res.msg || 'Comando enviado ao Rover ' + selectedRoverId);
  });
}

function sendEmergencyStop() {
  if (_baseSliderTimer) {
    clearTimeout(_baseSliderTimer);
    _baseSliderTimer = null;
  }
  const thr = document.getElementById('throttleSlider');
  const rud = document.getElementById('rudderSlider');
  if (thr) thr.value = 0;
  if (rud) rud.value = 0;
  const tv = document.getElementById('thrVal');
  const rv = document.getElementById('rudVal');
  if (tv) tv.innerText = '0%';
  if (rv) rv.innerText = '0%';
  sendAction(2); // ACTION_STOP
  showToast('🛑 PARAGEM DE EMERGÊNCIA ENVIADA!', true);
}

function sendAllRtl() {
  if (!confirm('Ativar RETURN HOME (RTL) para TODAS as bóias da frota?')) return;
  fetch('/api/control/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action: 7, rover_id: 255 })
  })
  .then(r => r.json())
  .then(res => {
    const m = document.getElementById('stateModal');
    if (m) m.style.display = 'none';
    showToast(res.msg || 'RETURN HOME (RTL) enviado para todas as bóias!');
    loadAllData();
  })
  .catch(() => showToast('Erro ao enviar Return Home para a frota', true));
}

// ============================================================================
// ANIMAÇÃO E SINALIZAÇÃO NÁUTICA NOS ROVERS POR MODO (0 A 6) VIA LORA
// ============================================================================
const MISSION_ROVER_ANIM_DEFS = [
  { bit: 0x01, name: 'Strobe', color: '#eab308' },
  { bit: 0x02, name: 'NAV BB/EB', color: '#10b981' },
  { bit: 0x04, name: 'Beacon', color: '#0284c7' },
  { bit: 0x08, name: 'Rainbow', color: '#a855f7' },
  { bit: 0x10, name: 'Chase', color: '#f97316' },
  { bit: 0x20, name: 'Police', color: '#ef4444' },
  { bit: 0x40, name: 'Boia Regata', color: '#ec4899' }
];
const MISSION_ROVER_MODE_INFO = [
  { id: 0, title: '0 • IDLE (Espera)', def: 0x04 },
  { id: 1, title: '1 • MANUAL', def: 0x02 },
  { id: 2, title: '2 • HOLDING STATION', def: 0x40 },
  { id: 3, title: '3 • ANCHORED (Ancorado)', def: 0x04 },
  { id: 4, title: '4 • MOVING TO TARGET', def: 0x02 },
  { id: 5, title: '5 • RTL (Regresso)', def: 0x03 },
  { id: 6, title: '6 • FAILSAFE / SOS', def: 0x21 }
];
let missionRoverLedAnims = MISSION_ROVER_MODE_INFO.map(m => m.def);
let missionRoverLedLoadedForId = -1;

function describeMissionRoverAnimMask(mask) {
  if (!mask) return 'DESLIGADO (OFF)';
  return MISSION_ROVER_ANIM_DEFS.filter(a => (mask & a.bit) !== 0).map(a => a.name).join(' + ');
}

function renderMissionRoverLedAnims() {
  const grid = document.getElementById('missionRoverLedModeGrid');
  if (!grid) return;
  grid.innerHTML = MISSION_ROVER_MODE_INFO.map(m => {
    const mask = missionRoverLedAnims[m.id] || 0;
    const isOff = (mask === 0);
    const chips = [
      `<button type="button" onclick="toggleMissionRoverAnimBit(${m.id}, 0)" style="padding:3px 8px;border-radius:999px;font-size:0.68rem;font-weight:700;cursor:pointer;border:1px solid ${isOff ? '#ef4444' : '#334155'};background:${isOff ? 'rgba(239,68,68,0.2)' : '#0f172a'};color:${isOff ? '#fca5a5' : '#94a3b8'};">OFF</button>`
    ].concat(MISSION_ROVER_ANIM_DEFS.map(a => {
      const on = (mask & a.bit) !== 0;
      return `<button type="button" onclick="toggleMissionRoverAnimBit(${m.id}, ${a.bit})" style="padding:3px 8px;border-radius:999px;font-size:0.68rem;font-weight:700;cursor:pointer;border:1px solid ${on ? a.color : '#334155'};background:${on ? a.color : '#0f172a'};color:${on ? '#fff' : '#94a3b8'};">${a.name}</button>`;
    })).join('');
    return `<div style="background:#0b1120;border:1px solid var(--border);border-radius:10px;padding:9px;">
      <div style="font-weight:700;font-size:0.8rem;color:var(--text);margin-bottom:2px;">${m.title}</div>
      <div style="font-size:0.68rem;color:#c084fc;font-weight:600;margin-bottom:5px;">Ativo: ${describeMissionRoverAnimMask(mask)}</div>
      <div style="display:flex;flex-wrap:wrap;gap:4px;">${chips}</div>
    </div>`;
  }).join('');
}

function toggleMissionRoverAnimBit(modeIdx, bit) {
  if (bit === 0) {
    missionRoverLedAnims[modeIdx] = 0;
  } else {
    missionRoverLedAnims[modeIdx] = (missionRoverLedAnims[modeIdx] || 0) ^ bit;
  }
  renderMissionRoverLedAnims();
}

function sendMissionRoverLedAnims(allRovers) {
  const targetId = allRovers ? 255 : (selectedRoverId || 1);
  fetch('/api/control/rover_leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ rover_id: targetId, led_mode_anims: missionRoverLedAnims })
  })
  .then(r => r.json())
  .then(res => {
    showToast(res.msg || 'Animações náuticas enviadas via LoRa!', !res.success);
  })
  .catch(() => showToast('Erro de comunicação com a Base', true));
}

function resetMissionRoverLedAnims() {
  if (!confirm('Repor o mapeamento náutico padrão nos Rovers e enviar via LoRa?')) return;
  fetch('/api/control/rover_leds', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ reset_defaults: true, rover_id: 255 })
  })
  .then(r => r.json())
  .then(res => {
    if (res.success && Array.isArray(res.rover_led_mode_anims)) {
      missionRoverLedAnims = res.rover_led_mode_anims.map(v => parseInt(v, 10) & 0x7F);
      renderMissionRoverLedAnims();
    }
    showToast(res.msg || 'Padrão náutico reposto!', !res.success);
  })
  .catch(() => showToast('Erro ao repor padrão náutico', true));
}
setTimeout(renderMissionRoverLedAnims, 50);

// --- MAPA LEAFLET ---
function initMap() {
  if (map || typeof L === 'undefined') return;

  const defaultLat = 38.7071;
  const defaultLng = -9.1355;

  map = L.map('fleetMap', {
    center: [defaultLat, defaultLng],
    zoom: 16,
    zoomControl: false,
    attributionControl: false
  });

  L.control.zoom({ position: 'topright' }).addTo(map);

  osmLayer = L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', { maxZoom: 19 }).addTo(map);
  satLayer = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}', { maxZoom: 19 });

  if (navigator.geolocation && !hasCenteredInitial) {
    navigator.geolocation.getCurrentPosition(pos => {
      if (!hasCenteredInitial && (!currentRoversData.length || (currentRoversData[0].lat === 0 && currentRoversData[0].lng === 0))) {
        map.setView([pos.coords.latitude, pos.coords.longitude], 16);
      }
    }, () => {}, { timeout: 3000, enableHighAccuracy: false });
  }

  noGoLayerGroup = L.layerGroup().addTo(map);
  fetchBaseNoGoZones();
  loadAllData();
}

function toggleMapLayer() {
  if (!map) return;
  if (isSat) {
    map.removeLayer(satLayer);
    map.addLayer(osmLayer);
    document.getElementById('layerBtn').innerHTML = '<i class=\"fa-solid fa-layer-group\"></i> Sat';
    isSat = false;
  } else {
    map.removeLayer(osmLayer);
    map.addLayer(satLayer);
    document.getElementById('layerBtn').innerHTML = '<i class=\"fa-solid fa-map\"></i> Mapa';
    isSat = true;
  }
}

function centerMapOnRovers() {
  if (!map) return;
  const sel = currentRoversData.find(r => r.id === selectedRoverId);
  if (sel && (sel.lat !== 0 || sel.lng !== 0)) {
    map.setView([sel.lat, sel.lng], 17);
    return;
  }
  const valid = currentRoversData.filter(r => r.lat !== 0 || r.lng !== 0);
  if (valid.length > 0) {
    const group = valid.map(r => [r.lat, r.lng]);
    if (group.length === 1) map.setView(group[0], 17);
    else map.fitBounds(L.latLngBounds(group).pad(0.2));
    return;
  }
  const validBuoys = (currentCircuitBuoys || []).filter(b => b.lat && b.lng && (b.lat !== 0 || b.lng !== 0));
  if (validBuoys.length > 0) {
    const group = validBuoys.map(b => [b.lat, b.lng]);
    if (group.length === 1) map.setView(group[0], 16);
    else map.fitBounds(L.latLngBounds(group).pad(0.25));
    return;
  }
  const validTargets = currentRoversData.filter(r => r.target_lat && r.target_lng && (r.target_lat !== 0 || r.target_lng !== 0));
  if (validTargets.length > 0) {
    const group = validTargets.map(r => [r.target_lat, r.target_lng]);
    if (group.length === 1) map.setView(group[0], 16);
    else map.fitBounds(L.latLngBounds(group).pad(0.25));
  }
}

// ============================================================================
// 1. CONSTANTES E GEOMETRIA DO PERCURSO (Arcos de Rondagem & Distâncias)
// ============================================================================
const ARC_RADIUS_FACTOR = 0.55;
const ARC_MIN = 0.000005;
const ARC_MAX = 0.00035;
const ARC_STEPS = 42;

function projDist(a, b) {
  const dx = (a.lng - b.lng) * Math.cos((a.lat + b.lat) * Math.PI / 360);
  const dy = a.lat - b.lat;
  return Math.sqrt(dx * dx + dy * dy);
}

function angleBetween(a, b) {
  return Math.atan2(b.lat - a.lat, (b.lng - a.lng) * Math.cos((a.lat + b.lat) * Math.PI / 360));
}

function pointFrom(center, r, ang) {
  return {
    lat: center.lat + r * Math.sin(ang),
    lng: center.lng + (r * Math.cos(ang)) / Math.cos(center.lat * Math.PI / 180)
  };
}

function normAngle(a) {
  while (a < 0) a += Math.PI * 2;
  while (a >= Math.PI * 2) a -= Math.PI * 2;
  return a;
}

/**
 * Calcula o trajeto suave (com arcos de rondagem port/starboard), pernas (legs) e distância total.
 * @param {Array} starts   - Boias com role === 'start'
 * @param {Array} marks    - Boias com role === 'mark' ou 'gate'
 * @param {Array} finishes - Boias com role === 'finish'
 */
function buildCoursePath(starts, marks, finishes) {
  const ordered = [];

  // 1. Ponto central da Linha de Largada (Start Gate)
  if (starts.length >= 2) {
    ordered.push({
      lat: (starts[0].lat + starts[1].lat) / 2,
      lng: (starts[0].lng + starts[1].lng) / 2,
      name: 'Start'
    });
  } else if (starts.length === 1) {
    ordered.push({ lat: starts[0].lat, lng: starts[0].lng, name: 'Start' });
  }

  // 2. Boias de Marcação (Marks)
  marks.forEach((m, idx) => {
    ordered.push({
      lat: m.lat,
      lng: m.lng,
      _isMark: true,
      roundingSide: m.rounding, // 'port' | 'starboard' | 'none' | 'gate'
      name: m.name || `Mark ${idx + 1}`
    });
  });

  // 3. Ponto central da Linha de Meta (Finish Gate)
  if (finishes.length >= 2) {
    ordered.push({
      lat: (finishes[0].lat + finishes[1].lat) / 2,
      lng: (finishes[0].lng + finishes[1].lng) / 2,
      name: 'Finish'
    });
  } else if (finishes.length === 1) {
    ordered.push({ lat: finishes[0].lat, lng: finishes[0].lng, name: 'Finish' });
  }

  // Fallback se só existirem boias de marcação
  if (!ordered.length && marks.length) {
    marks.forEach(m => ordered.push({
      lat: m.lat,
      lng: m.lng,
      _isMark: true,
      roundingSide: m.rounding,
      name: m.name
    }));
  }

  // 4. Calcular distância de cada perna (leg)
  const legs = [];
  let totalMeters = 0;
  for (let k = 0; k < ordered.length - 1; k++) {
    const from = ordered[k];
    const to = ordered[k + 1];
    const d = (window.L && window.L.latLng)
      ? window.L.latLng(from.lat, from.lng).distanceTo(window.L.latLng(to.lat, to.lng))
      : (projDist(from, to) * 111320);
    totalMeters += d;
    legs.push({
      legIndex: k + 1,
      fromName: from.name,
      toName: to.name,
      distanceMeters: Math.round(d),
      midLat: (from.lat + to.lat) / 2,
      midLng: (from.lng + to.lng) / 2
    });
  }

  // 5. Gerar coordenadas da linha com arcos de contorno nas boias (port / starboard)
  let smoothCoords = [];
  if (ordered.length >= 2) {
    const path = [ordered[0]];
    for (let i = 1; i < ordered.length - 1; i++) {
      const mark = ordered[i];
      if (!mark._isMark) { path.push(mark); continue; }
      const before = ordered[i - 1];
      const after = ordered[i + 1];
      if (!before || !after) { path.push(mark); continue; }

      const d1 = projDist(before, mark);
      const d2 = projDist(mark, after);
      let r = Math.min(d1, d2) * ARC_RADIUS_FACTOR;
      if (r < ARC_MIN) r = ARC_MIN;
      if (r > ARC_MAX) r = ARC_MAX;

      const angIn = angleBetween(before, mark);
      const angOut = angleBetween(mark, after);
      const vin = { x: (mark.lng - before.lng) * Math.cos((mark.lat + before.lat) * Math.PI / 360), y: (mark.lat - before.lat) };
      const vout = { x: (after.lng - mark.lng) * Math.cos((after.lat + mark.lat) * Math.PI / 360), y: (after.lat - mark.lat) };
      const cross = vin.x * vout.y - vin.y * vout.x;
      let leftTurn = cross > 0;

      // Forçar sentido do arco conforme Bombordo ('port') ou Estibordo ('starboard')
      if (mark.roundingSide === 'port') leftTurn = false;
      else if (mark.roundingSide === 'starboard') leftTurn = true;

      const entryAngle = angIn + (leftTurn ? -Math.PI / 2 : Math.PI / 2);
      const exitAngle = angOut + (leftTurn ? -Math.PI / 2 : Math.PI / 2);
      let aStart = normAngle(entryAngle), aEnd = normAngle(exitAngle);
      let sweep = leftTurn
        ? (aEnd - aStart <= 0 ? aEnd - aStart + Math.PI * 2 : aEnd - aStart)
        : (aEnd - aStart >= 0 ? aEnd - aStart - Math.PI * 2 : aEnd - aStart);

      const entryPt = pointFrom(mark, r, entryAngle);
      const exitPt = pointFrom(mark, r, exitAngle);
      path.push(entryPt);

      for (let s = 1; s < ARC_STEPS; s++) {
        const tStep = s / ARC_STEPS;
        const a = aStart + sweep * tStep;
        path.push(pointFrom(mark, r, a));
      }
      path.push(exitPt);
    }
    path.push(ordered[ordered.length - 1]);
    smoothCoords = path.map(p => [p.lat, p.lng]);
  } else if (ordered.length === 1) {
    smoothCoords = [[ordered[0].lat, ordered[0].lng]];
  }

  return { ordered, legs, totalMeters: Math.round(totalMeters), smoothCoords };
}

// ============================================================================
// 2. FUNÇÃO DE PLOTAGEM NO MAPA LEAFLET (Recebe mission.rovers / circuit_buoys da API)
// ============================================================================
let courseLayerGroup = null;
let lastCourseSignature = '';

/**
 * Desenha o circuito completo num mapa Leaflet.
 * @param {L.Map} map - Instância do mapa Leaflet
 * @param {Array} roversList - Array `mission.rovers` ou `circuit_buoys` recebido na telemetria
 */
function plotCourseOnMap(map, roversList = []) {
  if (!map) return;

  // Limpar camada anterior se existir
  if (courseLayerGroup) {
    courseLayerGroup.clearLayers();
  } else {
    courseLayerGroup = L.layerGroup().addTo(map);
  }

  const starts = [];
  const marks = [];
  const finishes = [];
  let markCounter = 0;

  // 1. Separar boias por role ('start', 'mark', 'finish', 'gate') e desenhar marcadores
  roversList.forEach((item, index) => {
    const lat = Number(item.target_lat ?? item.coordinates?.lat ?? item.lat);
    const lng = Number(item.target_lng ?? item.coordinates?.lng ?? item.lng);
    if (isNaN(lat) || isNaN(lng) || (lat === 0 && lng === 0)) return;

    let rawRole = String(item.role || 'mark').toLowerCase();
    let role = rawRole;
    if (rawRole.includes('start') || rawRole.includes('largada')) role = 'start';
    else if (rawRole.includes('finish') || rawRole.includes('meta') || rawRole.includes('chegada')) role = 'finish';
    else if (rawRole.includes('gate') || rawRole.includes('porta')) role = 'gate';
    else role = 'mark';

    const rounding = String(item.rounding || item.rounding_side || 'none').toLowerCase(); // 'port' | 'starboard' | 'gate' | 'none'
    const name = item.name || `Buoy ${index + 1}`;
    const macAddr = (item.mac_address && String(item.mac_address).includes(':')) ? item.mac_address : ((item.mac && String(item.mac).includes(':')) ? item.mac : null);

    const pointObj = { lat, lng, role, rounding, name, mac_address: macAddr };

    if (role === 'start') {
      starts.push(pointObj);
    } else if (role === 'finish') {
      finishes.push(pointObj);
    } else {
      marks.push(pointObj);
    }

    // Cor e texto do ícone consoante role / rounding
    let bgColor = '#f59e0b'; // mark default (amber)
    let badgeText = '';
    if (role === 'start') {
      bgColor = '#10b981'; // verde
      badgeText = 'S';
    } else if (role === 'finish') {
      bgColor = '#ef4444'; // vermelho
      badgeText = 'F';
    } else if (role === 'gate') {
      bgColor = '#8b5cf6'; // roxo
      badgeText = 'G';
    } else {
      markCounter++;
      badgeText = String(markCounter);
    }

    const pipColor = rounding === 'port' ? '#ef4444' : (rounding === 'starboard' ? '#10b981' : null);
    const pipText = rounding === 'port' ? 'P' : (rounding === 'starboard' ? 'S' : '');
    const pipHtml = pipColor
      ? `<span style="position:absolute;top:-5px;right:-5px;background:${pipColor};color:#fff;font-size:9px;font-weight:700;padding:1px 4px;border-radius:999px;border:1.5px solid #fff;">${pipText}</span>`
      : '';

    const icon = L.divIcon({
      className: 'course-buoy-icon',
      html: `<div style="position:relative;width:30px;height:30px;border-radius:50%;background:${bgColor};color:#fff;font-weight:700;font-size:13px;display:flex;align-items:center;justify-content:center;border:2px solid #fff;box-shadow:0 2px 6px rgba(0,0,0,0.35);">${badgeText}${pipHtml}</div>`,
      iconSize: [30, 30],
      iconAnchor: [15, 15]
    });

    const marker = L.marker([lat, lng], { icon }).addTo(courseLayerGroup);
    marker.bindPopup(`
      <b>${name}</b><br>
      Role: <b>${role}</b> | Rounding: <b>${rounding}</b><br>
      Rover MAC: <code>${macAddr || 'null (Sem Rover)'}</code><br>
      Target: ${lat.toFixed(6)}, ${lng.toFixed(6)}
    `);
  });

  // 2. Desenhar Linha de Largada (Start Gate) se houver >= 2 boias 'start'
  if (starts.length >= 2) {
    L.polyline([[starts[0].lat, starts[0].lng], [starts[1].lat, starts[1].lng]], {
      color: '#ff9800',
      weight: 5,
      opacity: 0.9,
      dashArray: '8, 6'
    }).bindPopup('<b>Start Gate</b>').addTo(courseLayerGroup);
  }

  // 3. Desenhar Linha de Meta (Finish Gate) se houver >= 2 boias 'finish'
  if (finishes.length >= 2) {
    L.polyline([[finishes[0].lat, finishes[0].lng], [finishes[1].lat, finishes[1].lng]], {
      color: '#0284c7',
      weight: 5,
      opacity: 0.9,
      dashArray: '8, 6'
    }).bindPopup('<b>Finish Gate</b>').addTo(courseLayerGroup);
  }

  // 4. Construir e desenhar a linha tracejada do percurso com arcos de rondagem
  const { legs, totalMeters, smoothCoords } = buildCoursePath(starts, marks, finishes);

  if (smoothCoords.length >= 2) {
    L.polyline(smoothCoords, {
      color: '#0ea5e9',
      weight: 4,
      opacity: 0.9,
      dashArray: '8, 6',
      lineJoin: 'round',
      lineCap: 'round'
    }).addTo(courseLayerGroup);
  }

  // 5. Desenhar etiquetas de distância a meio de cada perna (leg)
  legs.forEach(leg => {
    if (leg.distanceMeters > 0) {
      L.marker([leg.midLat, leg.midLng], {
        icon: L.divIcon({
          className: 'course-leg-badge',
          html: `<div style="background:rgba(15,23,42,0.85);color:#fff;font-size:11px;font-weight:600;padding:2px 6px;border-radius:6px;border:1px solid rgba(56,189,248,0.4);white-space:nowrap;text-align:center;">${leg.distanceMeters} m</div>`,
          iconSize: [64, 20],
          iconAnchor: [32, 10]
        }),
        interactive: false
      }).addTo(courseLayerGroup);
    }
  });

  return { totalMeters, legs };
}

function renderCircuitOnMap(buoys) {
  if (!map || !Array.isArray(buoys)) return;
  currentCircuitBuoys = buoys;
  const sig = JSON.stringify(buoys);
  if (sig === lastCourseSignature && courseLayerGroup) return;
  lastCourseSignature = sig;
  plotCourseOnMap(map, buoys);
}

function createRoverIconHtml(rover, isSelected) {
  const isOnline = !!rover.is_online;
  const heading = rover.heading_deg || 0;
  const code = rover.code ? rover.code.replace('ROVER-', 'R') : ('R' + rover.id);

  return `
    <div class=\"rover-icon-container\">
      <div class=\"rover-boat-pin ${isOnline ? 'online' : 'offline'} ${isSelected ? 'selected' : ''}\">
        <div class=\"rover-heading-arrow\" style=\"transform: rotate(${heading}deg);\"></div>
        <div class=\"rover-code-text\">${code}</div>
        <div class=\"rover-status-dot ${isOnline ? '' : 'offline'}\"></div>
      </div>
    </div>
  `;
}

function createTargetIconHtml(rover) {
  const code = rover.code ? rover.code.replace('ROVER-', 'R') : ('R' + rover.id);
  return `<div class=\"target-pin\" title=\"Alvo ${code}\">🎯</div>`;
}

function syncBaseNoGoZones() {
  fetch('/api/no-go-zones/sync', { method: 'POST' })
    .then(r => r.json())
    .then(() => {
      showToast('🌊 A sincronizar maré e zonas interditas com o Portal...');
      setTimeout(() => { fetchBaseNoGoZones(); loadAllData(); }, 1500);
    })
    .catch(() => showToast('⚠️ Erro ao pedir sincronização ao servidor', true));
}

function renderNoGoZonesOnFleetMap(zones) {
  if (!map) return;
  if (!noGoLayerGroup) noGoLayerGroup = L.layerGroup().addTo(map);
  noGoLayerGroup.clearLayers();
  if (!Array.isArray(zones) || zones.length === 0) return;

  zones.forEach(z => {
    if (!Array.isArray(z.polygon) || z.polygon.length < 3) return;
    const isAct = !!z.active_now;
    const poly = L.polygon(z.polygon, {
      color: isAct ? '#ef4444' : '#10b981',
      weight: isAct ? 2.5 : 1.8,
      fillColor: isAct ? '#ef4444' : '#10b981',
      fillOpacity: isAct ? 0.34 : 0.12,
      dashArray: isAct ? null : '5, 5'
    }).addTo(noGoLayerGroup);
    const tideRule = z.is_tidal ? ('Maré mín.: ' + Number(z.min_safe_tide_m || 0).toFixed(2) + 'm') : 'Permanente';
    const stTxt = isAct ? '<b style=\"color:#ef4444\">INTERDITA AGORA</b>' : '<b style=\"color:#10b981\">Navegável</b>';
    poly.bindPopup(`<b>${z.name || 'Zona'}</b><br>${stTxt}<br><small>${tideRule} • Margem ${Number(z.buffer_m || 0).toFixed(0)}m</small>`);
  });
}

function fetchBaseNoGoZones() {
  fetch('/api/no-go-zones')
    .then(r => r.json())
    .then(data => {
      if (data && Array.isArray(data.zones)) {
        noGoZonesCache = data.zones;
        if (typeof data.rev === 'number') lastNoGoRev = data.rev;
        renderNoGoZonesOnFleetMap(noGoZonesCache);
      }
    })
    .catch(() => {});
}

function updateRoverRouteDisplay(rov) {
  if (!map) return;
  const id = rov.id;
  if (roverRouteLines[id]) { map.removeLayer(roverRouteLines[id]); delete roverRouteLines[id]; }
  if (roverRouteWps[id]) { roverRouteWps[id].forEach(m => map.removeLayer(m)); delete roverRouteWps[id]; }

  if (!rov.route_active || !Array.isArray(rov.route_waypoints) || rov.route_waypoints.length < 2) return;
  const coords = [];
  if (rov.lat || rov.lng) coords.push([rov.lat, rov.lng]);
  const wIdx = rov.route_wp_idx || 0;
  for (let i = wIdx; i < rov.route_waypoints.length; i++) {
    coords.push(rov.route_waypoints[i]);
  }
  if (coords.length >= 2) {
    roverRouteLines[id] = L.polyline(coords, { color: '#10b981', weight: 3.5, opacity: 0.9 }).addTo(map);
  }
  const markers = [];
  for (let i = wIdx; i < rov.route_waypoints.length - 1; i++) {
    const m = L.circleMarker(rov.route_waypoints[i], {
      radius: 5, color: '#ffffff', weight: 2, fillColor: '#10b981', fillOpacity: 1
    }).addTo(map).bindTooltip('Desvio WP ' + (i + 1));
    markers.push(m);
  }
  roverRouteWps[id] = markers;
}

function sendNewCoordinates(roverId, lat, lng, force = false) {
  const body = {
    rover_id: roverId,
    action: 6, // ACTION_NAVIGATE
    lat: parseFloat(lat.toFixed(6)),
    lng: parseFloat(lng.toFixed(6)),
    force: !!force
  };

  fetch('/api/control/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  })
  .then(async r => ({ status: r.status, data: await r.json() }))
  .then(({ status, data: res }) => {
    if (status === 409 && res && res.requires_force) {
      if (confirm((res.msg || 'Destino em zona interdita ativa!') + ' Deseja forçar a ida para este ponto mesmo assim?')) {
        sendNewCoordinates(roverId, lat, lng, true);
      } else {
        showToast('⚠️ Navegação cancelada: destino em zona interdita (' + (res.zone || 'perigo') + ')', true);
        loadAllData();
      }
      return;
    }
    if (res && res.detour) {
      showToast(`🛡️ R${roverId}: Desvio seguro (${res.waypoints || 2} waypoints de contorno)`);
    } else {
      showToast(`📡 R${roverId}: Alvo enviado (${lat.toFixed(5)}, ${lng.toFixed(5)})`);
    }
    const rov = currentRoversData.find(r => r.id === roverId);
    if (rov) {
      rov.target_lat = lat;
      rov.target_lng = lng;
      updateRoverTargetDisplay(rov);
    }
    loadAllData();
  })
  .catch(() => showToast('⚠️ Erro ao enviar coordenadas', true));
}

function sendTargetCommand(actionCode) {
  const sel = currentRoversData.find(r => r.id === selectedRoverId);
  if (!sel || !sel.target_lat || !sel.target_lng) {
    showToast('⚠️ Arrasta o Rover ou Waypoint no mapa primeiro para definir o alvo!', true);
    return;
  }
  sendNewCoordinates(sel.id, sel.target_lat, sel.target_lng);
}

function sendHoldStation() {
  fetch('/api/control/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ rover_id: selectedRoverId, action: 1 })
  }).then(() => showToast('⚓ Rover em Manutenção de Posição (Hold)'));
}

function sendStopRover() {
  if (_baseSliderTimer) {
    clearTimeout(_baseSliderTimer);
    _baseSliderTimer = null;
  }
  const thr = document.getElementById('throttleSlider');
  const rud = document.getElementById('rudderSlider');
  if (thr) thr.value = 0;
  if (rud) rud.value = 0;
  const tv = document.getElementById('thrVal');
  const rv = document.getElementById('rudVal');
  if (tv) tv.innerText = '0%';
  if (rv) rv.innerText = '0%';
  fetch('/api/control/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ rover_id: selectedRoverId, action: 2 })
  }).then(() => showToast('🛑 Comando de Paragem enviado'));
}

function calcDistanceMeters(lat1, lon1, lat2, lon2) {
  const R = 6371000;
  const dLat = (lat2 - lat1) * Math.PI / 180;
  const dLon = (lon2 - lon1) * Math.PI / 180;
  const a = Math.sin(dLat / 2) * Math.sin(dLat / 2) +
            Math.cos(lat1 * Math.PI / 180) * Math.cos(lat2 * Math.PI / 180) *
            Math.sin(dLon / 2) * Math.sin(dLon / 2);
  return Math.round(R * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a)));
}

function updateRoverTargetDisplay(rov) {
  if (!map) return;
  const id = rov.id;
  const hasTarget = rov.target_lat && rov.target_lng && (rov.target_lat !== 0 || rov.target_lng !== 0);

  if (hasTarget) {
    const targetLatLng = [rov.target_lat, rov.target_lng];

    if (!targetMarkers[id]) {
      const targetIcon = L.divIcon({
        html: createTargetIconHtml(rov),
        className: 'custom-target-icon',
        iconSize: [28, 28],
        iconAnchor: [14, 14]
      });

      const tMarker = L.marker(targetLatLng, { icon: targetIcon, draggable: true, autoPan: true }).addTo(map);

      tMarker.on('dragstart', () => { isDragging = true; });
      tMarker.on('drag', (e) => {
        const p = e.target.getLatLng();
        document.getElementById('dragHintText').innerText = `Alvo R${id}: ${p.lat.toFixed(5)}, ${p.lng.toFixed(5)}`;
        document.getElementById('dragHint').style.display = 'block';
        if (targetLines[id] && roverMarkers[id]) {
          targetLines[id].setLatLngs([roverMarkers[id].getLatLng(), p]);
        }
      });
      tMarker.on('dragend', (e) => {
        isDragging = false;
        document.getElementById('dragHint').style.display = 'none';
        const p = e.target.getLatLng();
        if (selectedRoverId !== id) changeRover(id);
        sendNewCoordinates(id, p.lat, p.lng);
      });

      targetMarkers[id] = tMarker;
    } else {
      targetMarkers[id].setLatLng(targetLatLng);
    }

    if (roverMarkers[id]) {
      const currentLatLng = roverMarkers[id].getLatLng();
      const rState = String(rov.reposition_state || 'none').toLowerCase();
      const isDraggingAlert = !!rov.anchor_drag_alert || rState === 'requested';
      const isRepositioning = ['retracting_anchor', 'moving_to_target', 're_anchoring'].includes(rState);
      const lineColor = isDraggingAlert ? '#ef4444' : (isRepositioning ? '#f59e0b' : '#06b6d4');
      if (!targetLines[id]) {
        targetLines[id] = L.polyline([currentLatLng, targetLatLng], {
          color: lineColor, weight: isDraggingAlert ? 3 : 2, opacity: 0.85, dashArray: '6, 8'
        }).addTo(map);
      } else {
        targetLines[id].setLatLngs([currentLatLng, targetLatLng]);
        targetLines[id].setStyle({ color: lineColor, weight: isDraggingAlert ? 3 : 2 });
      }
    }

    const rStateC = String(rov.reposition_state || 'none').toLowerCase();
    const isDraggingAlertC = !!rov.anchor_drag_alert || rStateC === 'requested';
    const isRepositioningC = ['retracting_anchor', 'moving_to_target', 're_anchoring'].includes(rStateC);
    const isAnchoredC = rov.motor_status === 'anchored' || rov.anchor_status === 'deployed';
    if (isAnchoredC || isDraggingAlertC || isRepositioningC) {
      const wRad = Math.max(8, Number(rov.watch_radius_m || 18));
      const cCol = isDraggingAlertC ? '#ef4444' : (isRepositioningC ? '#f59e0b' : '#22c55e');
      if (!watchCircles[id]) {
        watchCircles[id] = L.circle(targetLatLng, {
          radius: wRad, color: cCol, weight: 1.5, dashArray: '4, 5', fillColor: cCol, fillOpacity: isDraggingAlertC ? 0.14 : 0.05, interactive: false
        }).addTo(map);
      } else {
        watchCircles[id].setLatLng(targetLatLng);
        watchCircles[id].setRadius(wRad);
        watchCircles[id].setStyle({ color: cCol, fillColor: cCol, fillOpacity: isDraggingAlertC ? 0.14 : 0.05 });
      }
    } else if (watchCircles[id]) {
      map.removeLayer(watchCircles[id]);
      delete watchCircles[id];
    }
  } else {
    if (targetMarkers[id]) { map.removeLayer(targetMarkers[id]); delete targetMarkers[id]; }
    if (targetLines[id]) { map.removeLayer(targetLines[id]); delete targetLines[id]; }
    if (watchCircles[id]) { map.removeLayer(watchCircles[id]); delete watchCircles[id]; }
  }
}

function getReposLabelPt(st) {
  const mapLbl = {
    requested: 'Pedido de Recolocação',
    retracting_anchor: 'A recolher âncora (motor travado)',
    moving_to_target: 'Em trânsito para o alvo',
    re_anchoring: 'A lançar âncora no alvo',
    dismissed: 'Posição aceite',
    none: 'Normal'
  };
  return mapLbl[st] || 'Normal';
}

function approveRepositionBase(roverId, force = false) {
  const rov = currentRoversData.find(x => x.id === Number(roverId));
  const code = (rov && rov.code) ? rov.code : ('ROVER-' + roverId);
  if (!force && !confirm(`Aprovar recolocação automática de ${code}?\\n\\nO Rover irá: 1) Recolher a âncora com o motor parado, 2) Navegar ao ponto alvo, 3) Re-ancorar e notificar o Portal.`)) {
    return;
  }
  const body = { action: 22, rover_id: Number(roverId), force: !!force };
  if (rov && (rov.target_lat || rov.target_lng)) {
    body.lat = rov.target_lat;
    body.lng = rov.target_lng;
  }
  fetch('/api/control/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  })
  .then(async r => ({ status: r.status, data: await r.json() }))
  .then(({ status, data: res }) => {
    if (status === 409 && res && res.requires_force) {
      if (confirm((res.msg || 'Alvo em zona interdita ativa!') + ' Forçar recolocação?')) {
        approveRepositionBase(roverId, true);
      }
      return;
    }
    showToast(res.msg || `Recolocação iniciada para ${code}`);
    loadAllData();
  })
  .catch(() => showToast('⚠️ Erro ao enviar ordem de recolocação', true));
}

function dismissDragBase(roverId) {
  fetch('/api/control/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action: 23, rover_id: Number(roverId) })
  })
  .then(r => r.json())
  .then(res => {
    showToast(res.msg || 'Alerta de deriva aceite como nova referência');
    loadAllData();
  })
  .catch(() => showToast('⚠️ Erro ao aceitar posição', true));
}

function renderBaseDriftAlerts(rovers) {
  const bar = document.getElementById('baseDriftAlertsBar');
  if (!bar) return;
  const list = Array.isArray(rovers) ? rovers : [];
  const reqs = list.filter(r => !!r.anchor_drag_alert || r.reposition_state === 'requested');
  const moving = list.filter(r => ['retracting_anchor', 'moving_to_target', 're_anchoring'].includes(r.reposition_state));

  if (reqs.length === 0 && moving.length === 0) {
    bar.style.display = 'none';
    bar.innerHTML = '';
    lastAlertSig = '';
    return;
  }

  let html = '';
  reqs.forEach(r => {
    const code = r.code || ('R' + r.id);
    const driftTxt = Number(r.drift_m || 0).toFixed(1);
    const brgTxt = Number(r.drift_bearing_deg || 0).toFixed(0);
    const radTxt = Number(r.watch_radius_m || 18);
    html += `
      <div style="background:rgba(239,68,68,0.16);border:1px solid #ef4444;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;">
        <div style="font-size:0.84rem;color:#fecaca;">
          <strong style="color:#fca5a5;"><i class="fa-solid fa-triangle-exclamation"></i> BÓIA A GARRAR (${code})</strong>
          <span style="margin-left:6px;">Deriva <b>${driftTxt} m</b> @ ${brgTxt}° (Raio vigia ${radTxt} m). A aguardar ordem do operador.</span>
        </div>
        <div style="display:flex;gap:6px;flex-wrap:wrap;">
          <button type="button" onclick="approveRepositionBase(${r.id})" class="btn" style="background:#ef4444;color:#fff;padding:7px 11px;font-size:0.78rem;font-weight:700;">
            <i class="fa-solid fa-arrows-to-dot"></i> Aprovar Recolocação
          </button>
          <button type="button" onclick="dismissDragBase(${r.id})" class="btn btn-secondary" style="padding:7px 10px;font-size:0.78rem;">
            <i class="fa-solid fa-check"></i> Aceitar Posição
          </button>
        </div>
      </div>`;
  });

  moving.forEach(r => {
    const code = r.code || ('R' + r.id);
    const phase = getReposLabelPt(r.reposition_state);
    const driftTxt = Number(r.drift_m || 0).toFixed(1);
    html += `
      <div style="background:rgba(245,158,11,0.16);border:1px solid #f59e0b;border-radius:10px;padding:10px 12px;display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;">
        <div style="font-size:0.84rem;color:#fde68a;">
          <strong style="color:#fbbf24;"><i class="fa-solid fa-triangle-exclamation"></i> BOIA EM MOVIMENTO (${code})</strong>
          <span style="margin-left:6px;">${phase} • Distância ao alvo: <b>${driftTxt} m</b>.</span>
        </div>
        <button type="button" onclick="changeRover(${r.id}); sendEmergencyStop();" class="btn" style="background:#dc2626;color:#fff;padding:6px 10px;font-size:0.76rem;font-weight:700;">
          <i class="fa-solid fa-ban"></i> Parar
        </button>
      </div>`;
  });

  bar.style.display = 'flex';
  bar.innerHTML = html;

  const sig = reqs.map(r => r.id + ':req').concat(moving.map(r => r.id + ':' + r.reposition_state)).join('|');
  if (sig && sig !== lastAlertSig) {
    lastAlertSig = sig;
    if (reqs.length > 0) {
      showToast(`⚠️ ${reqs[0].code || ('R' + reqs[0].id)} a garrar (${Number(reqs[0].drift_m || 0).toFixed(1)}m)!`, true);
    }
  }
}

// Toast Notifier
let toastTimeout = null;
function showToast(msg, isError = false) {
  const banner = document.getElementById('toastBanner');
  const text = document.getElementById('toastMsg');
  if (!banner || !text) return;

  banner.style.background = isError ? '#7f1d1d' : '#064e3b';
  banner.style.borderColor = isError ? '#ef4444' : '#10b981';
  banner.style.color = isError ? '#fca5a5' : '#a7f3d0';
  text.innerText = msg;
  banner.style.display = 'block';

  if (toastTimeout) clearTimeout(toastTimeout);
  toastTimeout = setTimeout(() => { banner.style.display = 'none'; }, 3500);
}

// --- GESTÃO DE BÓIAS (TAB REGATA) ---
function renderRoversTable(rovers) {
  const tbody = document.getElementById('roversTbody');
  if (!tbody || tbody.contains(document.activeElement)) return;

  if (!rovers || rovers.length === 0) {
    tbody.innerHTML = '<tr><td colspan="8" style="text-align:center;color:var(--muted);padding:16px;">Nenhum rover na frota.</td></tr>';
    return;
  }

  let html = '';
  rovers.forEach(r => {
    const isOnline = r.is_online;
    const isSelected = (selectedRoverId === r.id);
    const batCol = (r.battery_pct < 25) ? 'var(--red)' : ((r.battery_pct < 50) ? 'var(--yellow)' : 'var(--green)');
    const curRole = (r.role || 'mark').toLowerCase();
    const curRnd = (r.rounding || r.rounding_side || 'none').toLowerCase();
    const vis = getBuoyVisualInfo(curRole, curRnd);

    let optHtml = '';
    rolesList.forEach(ro => {
      optHtml += `<option value=\"${ro.val}\" ${(curRole === ro.val) ? 'selected' : ''}>${ro.label}</option>`;
    });

    let rndHtml = '';
    roundingsList.forEach(rn => {
      rndHtml += `<option value=\"${rn.val}\" ${(curRnd === rn.val) ? 'selected' : ''}>${rn.label}</option>`;
    });

    html += `<tr id=\"rRow_${r.id}\">
      <td><strong>${r.id}</strong></td>
      <td><input type=\"text\" class=\"r-name\" value=\"${r.name || ('Rover ' + r.id)}\" style=\"width:105px;padding:6px;\"></td>
      <td><input type=\"text\" class=\"r-mac\" value=\"${r.mac || r.mac_address || ''}\" style=\"width:125px;font-family:monospace;padding:6px;\"></td>
      <td><select class=\"r-role\" style=\"width:130px;padding:6px;\">${optHtml}</select></td>
      <td>
        <div style=\"display:flex;align-items:center;gap:6px;\">
          <span title=\"${vis.ledPt}\" style=\"width:12px;height:12px;border-radius:50%;background:${vis.color};border:1.5px solid ${vis.border};display:inline-block;flex-shrink:0;\"></span>
          <select class=\"r-rounding\" style=\"width:140px;padding:6px;\">${rndHtml}</select>
        </div>
      </td>
      <td>
        <div style=\"display:flex;gap:4px;\">
          <input type=\"number\" step=\"0.000001\" class=\"r-lat\" value=\"${(r.target_lat || 0).toFixed(6)}\" placeholder=\"Lat\" style=\"width:85px;padding:6px;\">
          <input type=\"number\" step=\"0.000001\" class=\"r-lng\" value=\"${(r.target_lng || 0).toFixed(6)}\" placeholder=\"Lng\" style=\"width:85px;padding:6px;\">
        </div>
      </td>
      <td>
        <span class=\"badge\" style=\"background:${isOnline ? '#065f46' : '#7f1d1d'};color:${isOnline ? '#6ee7b7' : '#fca5a5'};font-size:0.7rem;\">
          ${isOnline ? 'ONLINE' : 'OFFLINE'}
        </span>
        ${isOnline ? `<strong style=\"color:${batCol};margin-left:4px;\">${r.battery_pct}%</strong>` : ''}
        ${isOnline && r.anchor_depth_m > 0.05 ? `<div style=\"font-size:0.7rem;color:var(--yellow);margin-top:2px;\"><i class=\"fa-solid fa-anchor\"></i> ${r.anchor_depth_m.toFixed(2)}m</div>` : ''}
      </td>
      <td>
        <div style=\"display:flex;gap:4px;\">
          ${isSelected 
            ? `<button type=\"button\" class=\"btn\" style=\"background:#059669;color:#fff;padding:4px 8px;font-size:0.75rem;\" title=\"Ativo\"><i class=\"fa-solid fa-check\"></i> Ativo</button>` 
            : `<button type=\"button\" onclick=\"changeRover(${r.id})\" class=\"btn btn-primary\" style=\"padding:4px 8px;font-size:0.75rem;\">Selecionar</button>`}
          <button type=\"button\" onclick=\"deleteRow(${r.id})\" class=\"btn btn-danger\" style=\"padding:4px 8px;font-size:0.75rem;\">
            <i class=\"fa-solid fa-trash\"></i>
          </button>
        </div>
      </td>
    </tr>`;
  });

  tbody.innerHTML = html;
}

function deleteRow(id) {
  const row = document.getElementById('rRow_' + id);
  if (row) row.remove();
}

function addRow() {
  const tbody = document.getElementById('roversTbody');
  const id = tbody.children.length + 1;
  const tr = document.createElement('tr');
  tr.id = 'rRow_' + id;
  
  let optHtml = '';
  rolesList.forEach((ro, i) => {
    optHtml += `<option value=\"${ro.val}\" ${ro.val === 'mark' ? 'selected' : ''}>${ro.label}</option>`;
  });
  let rndHtml = '';
  roundingsList.forEach((rn, i) => {
    rndHtml += `<option value=\"${rn.val}\" ${rn.val === 'port' ? 'selected' : ''}>${rn.label}</option>`;
  });

  tr.innerHTML = `<td><strong>${id}</strong></td>
    <td><input type=\"text\" class=\"r-name\" value=\"WD-Boia-${id}\" style=\"width:105px;padding:6px;\"></td>
    <td><input type=\"text\" class=\"r-mac\" value=\"00:00:00:00:00:0${id}\" style=\"width:125px;font-family:monospace;padding:6px;\"></td>
    <td><select class=\"r-role\" style=\"width:130px;padding:6px;\">${optHtml}</select></td>
    <td><select class=\"r-rounding\" style=\"width:140px;padding:6px;\">${rndHtml}</select></td>
    <td>
      <div style=\"display:flex;gap:4px;\">
        <input type=\"number\" step=\"0.000001\" class=\"r-lat\" value=\"0.000000\" style=\"width:85px;padding:6px;\">
        <input type=\"number\" step=\"0.000001\" class=\"r-lng\" value=\"0.000000\" style=\"width:85px;padding:6px;\">
      </div>
    </td>
    <td><span class=\"badge\" style=\"background:#334155;color:#94a3b8;font-size:0.7rem;\">NOVO</span></td>
    <td>
      <button type=\"button\" onclick=\"deleteRow(${id})\" class=\"btn btn-danger\" style=\"padding:4px 8px;font-size:0.75rem;\">
        <i class=\"fa-solid fa-trash\"></i>
      </button>
    </td>`;
  tbody.appendChild(tr);
}

function saveRovers() {
  const raceId = document.getElementById('raceIdInput').value;
  const missionName = document.getElementById('missionNameInput').value;
  const rows = document.querySelectorAll('#roversTbody tr');
  const rovers = [];

  rows.forEach((r, idx) => {
    const nameInput = r.querySelector('.r-name');
    if (!nameInput) return;
    const name = nameInput.value;
    const mac = r.querySelector('.r-mac').value;
    const role = r.querySelector('.r-role').value;
    const roundingEl = r.querySelector('.r-rounding');
    const rounding = roundingEl ? roundingEl.value : 'none';
    const lat = parseFloat(r.querySelector('.r-lat').value) || 0.0;
    const lng = parseFloat(r.querySelector('.r-lng').value) || 0.0;
    rovers.push({ id: idx + 1, name: name, mac_address: mac, role: role, rounding: rounding, rounding_side: rounding, lat: lat, lng: lng });
  });

  fetch('/api/mission/rovers', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ race_id: raceId, mission_name: missionName, rovers: rovers })
  })
  .then(r => r.json())
  .then(res => {
    showToast('Lista de ' + res.rover_count + ' bóias guardada no MicroSD!');
    loadAllData();
  })
  .catch(err => alert('Erro ao gravar: ' + err));
}

function removeSelectedRover() {
  if (!currentRoversData || currentRoversData.length === 0) {
    showToast('Não existem rovers na lista para remover.', true);
    return;
  }
  const sel = currentRoversData.find(r => r.id === selectedRoverId) || currentRoversData[0];
  const label = sel ? (sel.code || ('ROVER-' + sel.id)) : ('Rover #' + selectedRoverId);
  if (!confirm('Tem a certeza que deseja remover o ' + label + ' da lista?')) return;

  fetch('/api/mission/rover/remove', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ rover_id: sel ? sel.id : selectedRoverId })
  })
  .then(r => r.json())
  .then(res => {
    if (res.status === 'ok') {
      const remId = res.removed_id;
      if (map) {
        if (roverMarkers[remId]) { map.removeLayer(roverMarkers[remId]); delete roverMarkers[remId]; }
        if (targetMarkers[remId]) { map.removeLayer(targetMarkers[remId]); delete targetMarkers[remId]; }
        if (targetLines[remId]) { map.removeLayer(targetLines[remId]); delete targetLines[remId]; }
      }
      selectedRoverId = res.selected_rover_id || 0;
      showToast('🗑️ ' + label + ' removido com sucesso!');
      loadAllData();
    } else {
      showToast(res.message || 'Erro ao remover rover', true);
    }
  })
  .catch(() => showToast('Erro de comunicação ao remover rover', true));
}

function clearRovers() {
  if (confirm('Tem a certeza que deseja limpar toda a lista de bóias?')) {
    fetch('/api/mission/clear', { method: 'POST' })
      .then(r => r.json())
      .then(() => {
        if (map) {
          Object.keys(roverMarkers).forEach(k => { map.removeLayer(roverMarkers[k]); delete roverMarkers[k]; });
          Object.keys(targetMarkers).forEach(k => { map.removeLayer(targetMarkers[k]); delete targetMarkers[k]; });
          Object.keys(targetLines).forEach(k => { map.removeLayer(targetLines[k]); delete targetLines[k]; });
        }
        loadAllData();
      });
  }
}

// --- ATUALIZAÇÃO CONTÍNUA DE TELEMETRIA ---
function loadAllData(forceMapCenter = false) {
  // 1. Carrega dados de telemetria em tempo real
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      currentRoversData = data.rovers || [];
      const sel = data.selected || (currentRoversData.length ? currentRoversData.find(r => r.id === selectedRoverId) || currentRoversData[0] : null);
      if (sel) selectedRoverId = sel.id;
      else selectedRoverId = 0;

      const cName = data.circuit_name || data.mission_name;
      const cId = data.circuit_id || 0;
      const topCircuitEl = document.getElementById('topCircuitText');
      if (topCircuitEl && cName) {
        topCircuitEl.innerText = (cId > 0 ? ('#' + cId + ' • ') : '') + cName;
      }

      const tideBadge = document.getElementById('topTideBadge');
      const ngMeta = data.no_go_zones_meta || null;
      if (tideBadge) {
        const hasTide = data.tide && data.tide.valid;
        const activeZ = ngMeta ? (ngMeta.active || 0) : 0;
        const totalZ = ngMeta ? (ngMeta.total || 0) : 0;
        if (hasTide || totalZ > 0) {
          tideBadge.style.display = 'inline-flex';
          const tTxt = hasTide
            ? ('🌊 ' + Number(data.tide.height_m || 0).toFixed(2) + 'm (' + (data.tide.status || '') + ')')
            : '🌊 Sem maré';
          const zTxt = totalZ > 0 ? (' • ' + activeZ + '/' + totalZ + ' interdita(s)') : '';
          tideBadge.innerText = tTxt + zTxt;
          tideBadge.style.borderColor = activeZ > 0 ? 'rgba(239,68,68,0.55)' : 'rgba(14,165,233,0.38)';
          tideBadge.style.background = activeZ > 0 ? 'rgba(239,68,68,0.16)' : 'rgba(14,165,233,0.14)';
          tideBadge.style.color = activeZ > 0 ? '#fca5a5' : '#38bdf8';
        } else {
          tideBadge.style.display = 'none';
        }
      }
      if (ngMeta && typeof ngMeta.rev === 'number' && ngMeta.rev !== lastNoGoRev) {
        lastNoGoRev = ngMeta.rev;
        fetchBaseNoGoZones();
      }

      // Dropdowns e Chips
      let chipHtml = '';
      let optHtml = '';
      currentRoversData.forEach(r => {
        const isSel = (r.id === selectedRoverId);
        const code = r.code ? r.code.replace('ROVER-', 'R') : ('R' + r.id);
        const dotCls = r.is_online ? 'online' : 'offline';
        const p = r.battery_pct !== undefined ? r.battery_pct : 0;
        
        chipHtml += `<span class=\"fleet-chip ${isSel ? 'active' : ''}\" id=\"chip_${r.id}\" onclick=\"changeRover(${r.id})\">
          <i class=\"fa-solid fa-sailboat\"></i> ${code} <span class=\"dot ${dotCls}\"></span> <b>${p}%</b>
        </span>`;

        optHtml += `<option value=\"${r.id}\" ${isSel ? 'selected' : ''}>${code} (${p}%)</option>`;
      });

      const chipsEl = document.getElementById('fleetChipsBar');
      const finalChipHtml = chipHtml || '<span style="color:var(--muted);font-size:0.8rem;padding:4px 8px;">Sem rovers na frota</span>';
      if (chipsEl && chipsEl.dataset.lastHtml !== finalChipHtml) {
        const prevScroll = chipsEl.scrollLeft;
        chipsEl.innerHTML = finalChipHtml;
        chipsEl.dataset.lastHtml = finalChipHtml;
        chipsEl.scrollLeft = prevScroll;
      }
      const finalOptHtml = optHtml || '<option value="0">Sem Rovers</option>';
      ['mapRoverSelect', 'targetRoverSelect', 'batRoverSelect'].forEach(selId => {
        const el = document.getElementById(selId);
        if (el) {
          if (el.dataset.lastHtml !== finalOptHtml) {
            el.innerHTML = finalOptHtml;
            el.dataset.lastHtml = finalOptHtml;
          }
          if (selectedRoverId > 0) el.value = String(selectedRoverId);
        }
      });

      // Atualiza HUD do Mapa
      if (sel) {
        const isOnline = !!sel.is_online;
        const fixBadge = document.getElementById('fixStatusBadge');
        if (fixBadge) {
          fixBadge.innerText = isOnline ? '● ONLINE' : '○ OFFLINE';
          fixBadge.style.color = isOnline ? 'var(--green)' : 'var(--red)';
          fixBadge.style.borderColor = isOnline ? 'var(--green)' : 'var(--red)';
        }

        const p = sel.battery_pct || 0;
        const batCol = p < 25 ? 'var(--red)' : (p < 50 ? 'var(--yellow)' : 'var(--green)');
        document.getElementById('batVal').innerText = p + '%';
        document.getElementById('speedVal').innerText = (sel.speed_knots || 0).toFixed(1) + ' kn';
        const cmpAct = !!sel.compass_active;
        document.getElementById('headingVal').innerText = (sel.heading_deg || 0).toFixed(0) + '°' + (cmpAct ? ' BNO' : '');
        const hIcon = document.getElementById('headingIcon');
        if (hIcon) hIcon.style.color = cmpAct ? 'var(--green)' : 'var(--muted)';
        const tPill = document.getElementById('tiltPill');
        const tVal = document.getElementById('tiltVal');
        if (tPill && tVal) {
          tPill.style.display = cmpAct ? 'inline-flex' : 'none';
          tVal.innerText = `R:${(sel.roll_deg || 0).toFixed(1)}° P:${(sel.pitch_deg || 0).toFixed(1)}°`;
        }
        document.getElementById('rssiVal').innerText = (sel.rssi || 0) + ' dBm';

        // Coordenadas na barra inferior
        document.getElementById('curCoordTxt').innerText = `${(sel.lat || 0).toFixed(6)}, ${(sel.lng || 0).toFixed(6)}`;
        if (sel.target_lat && sel.target_lng && (sel.target_lat !== 0 || sel.target_lng !== 0)) {
          const dist = calcDistanceMeters(sel.lat, sel.lng, sel.target_lat, sel.target_lng);
          document.getElementById('tgtCoordTxt').innerText = `${sel.target_lat.toFixed(5)}, ${sel.target_lng.toFixed(5)} (${dist}m)`;
        } else {
          document.getElementById('tgtCoordTxt').innerText = 'Nenhum alvo definido';
        }

        // Atualiza Comandos + Bússola Visual + Esferas Inclinómetro Todo-Terreno
        document.getElementById('curMotor').innerText = sel.motor_status !== undefined ? sel.motor_status : 'idle';
        document.getElementById('curAnchor').innerText = sel.anchor_status !== undefined ? sel.anchor_status : 'retracted';
        document.getElementById('curDepth').innerText = (sel.anchor_depth_m || 0).toFixed(1) + ' m';
        document.getElementById('curRssi').innerText = (sel.rssi || 0) + ' dBm';
        const elDrift = document.getElementById('curDrift');
        const elDriftMeta = document.getElementById('curDriftMeta');
        const elRepos = document.getElementById('curReposState');
        const dM = Number(sel.drift_m || 0);
        const dBrg = Number(sel.drift_bearing_deg || 0);
        const wRad = Number(sel.watch_radius_m || 18);
        const rState = String(sel.reposition_state || 'none');
        if (elDrift) {
          elDrift.innerText = dM.toFixed(1) + ' m';
          elDrift.style.color = (sel.anchor_drag_alert || rState === 'requested')
            ? 'var(--red)'
            : ((wRad > 0 && dM > wRad * 0.75) ? 'var(--yellow)' : 'var(--green)');
        }
        if (elDriftMeta) {
          elDriftMeta.innerText = `${dBrg.toFixed(0)}° / Raio ${wRad}m`;
        }
        if (elRepos) {
          elRepos.innerText = getReposLabelPt(rState);
          elRepos.style.color = (rState === 'requested')
            ? 'var(--red)'
            : (['retracting_anchor', 'moving_to_target', 're_anchoring'].includes(rState) ? 'var(--yellow)' : 'var(--muted)');
        }
        const cmdHomeEl = document.getElementById('cmdHomeBadge');
        if (cmdHomeEl) {
          const hmOk = !!sel.home_set;
          cmdHomeEl.innerText = hmOk ? 'HOME RTL: OK' : 'HOME RTL: --';
          cmdHomeEl.style.color = hmOk ? '#6ee7b7' : '#fcd34d';
          cmdHomeEl.style.background = hmOk ? 'rgba(16,185,129,0.2)' : 'rgba(245,158,11,0.15)';
          cmdHomeEl.style.borderColor = hmOk ? 'var(--green)' : 'var(--yellow)';
        }
        const hdg = sel.heading_deg || 0;
        const dirs = ['N','NE','E','SE','S','SO','O','NO'];
        const cardDir = dirs[Math.round(((hdg % 360) + 360) % 360 / 45) % 8];
        const elCmp = document.getElementById('curCompass');
        if (elCmp) {
          elCmp.innerText = `${hdg.toFixed(1)}°`;
          elCmp.style.color = cmpAct ? 'var(--primary)' : 'var(--yellow)';
        }
        const elCardDir = document.getElementById('baseCmpCardDir');
        if (elCardDir) elCardDir.innerText = cardDir;
        const elNeedle = document.getElementById('baseCmpNeedle');
        if (elNeedle) elNeedle.style.transform = `rotate(${hdg.toFixed(1)}deg)`;
        const elSrc = document.getElementById('baseCmpSource');
        if (elSrc) {
          elSrc.innerText = cmpAct ? 'GY-BNO055 (NDOF)' : 'GPS COG';
          elSrc.style.color = cmpAct ? '#38bdf8' : 'var(--yellow)';
        }
        const rDeg = sel.roll_deg || 0;
        const pDeg = sel.pitch_deg || 0;
        const elRollVal = document.getElementById('baseRollVal');
        if (elRollVal) elRollVal.innerText = `${rDeg.toFixed(1)}°`;
        const elPitchVal = document.getElementById('basePitchVal');
        if (elPitchVal) elPitchVal.innerText = `${pDeg.toFixed(1)}°`;
        const elRollSph = document.getElementById('baseRollSphere');
        if (elRollSph) {
          const rClamp = Math.max(-65, Math.min(65, rDeg));
          elRollSph.style.transform = `rotate(${rClamp.toFixed(1)}deg)`;
        }
        const elPitchSph = document.getElementById('basePitchSphere');
        if (elPitchSph) {
          const pClamp = Math.max(-65, Math.min(65, pDeg));
          elPitchSph.style.transform = `rotate(${(-pClamp).toFixed(1)}deg)`;
        }
        const elCal = document.getElementById('curCompassCal');
        if (elCal) {
          elCal.innerText = cmpAct ? `Sys ${sel.compass_cal_sys || 0}/3 • Mag ${sel.compass_cal_mag || 0}/3` : 'OFFLINE (GPS)';
          elCal.style.color = cmpAct ? ((sel.compass_cal_mag >= 2) ? 'var(--green)' : 'var(--yellow)') : 'var(--muted)';
        }

        // Atualiza Bateria
        const v = sel.battery_voltage || 0;
        const vc = (v / 4.0);
        document.getElementById('batPct').innerText = p + '%';
        document.getElementById('batPct').style.color = batCol;
        document.getElementById('batBar').style.width = p + '%';
        document.getElementById('batBar').style.background = batCol;
        document.getElementById('vTotVal').innerText = v.toFixed(2) + ' V';
        document.getElementById('vCellVal').innerText = vc.toFixed(2) + ' V/cel';
        document.querySelectorAll('.cell-v').forEach(el => el.innerText = vc.toFixed(2) + ' V');

        const h = document.getElementById('batHealth');
        if (h) {
          h.innerText = p < 20 ? 'CRÍTICO' : (p < 40 ? 'BAIXA' : 'NORMAL');
          h.style.color = batCol;
        }

        if (missionRoverLedLoadedForId !== selectedRoverId) {
          const animSrc = (Array.isArray(sel.led_mode_anims) && sel.led_mode_anims.length === 7)
            ? sel.led_mode_anims
            : (Array.isArray(data.rover_led_mode_anims) && data.rover_led_mode_anims.length === 7 ? data.rover_led_mode_anims : null);
          if (animSrc) {
            missionRoverLedAnims = animSrc.map(v => parseInt(v, 10) & 0x7F);
            missionRoverLedLoadedForId = selectedRoverId;
            renderMissionRoverLedAnims();
          }
        }
      }

      // Resumo de Bateria de Toda a Frota
      let batListHtml = '';
      currentRoversData.forEach(r => {
        const bp = r.battery_pct || 0;
        const bCol = bp < 25 ? 'var(--red)' : (bp < 50 ? 'var(--yellow)' : 'var(--green)');
        const code = r.code ? r.code.replace('ROVER-', 'Rover ') : ('Rover ' + r.id);
        batListHtml += `
          <div style=\"display:flex;align-items:center;justify-content:space-between;padding:8px 12px;background:rgba(255,255,255,0.03);border:1px solid var(--card-border);border-radius:8px;\">
            <div style=\"display:flex;align-items:center;gap:8px;\">
              <span class=\"dot ${r.is_online ? 'online' : 'offline'}\"></span>
              <strong>${code}</strong>
              <span style=\"font-size:0.75rem;color:var(--muted);\">(${r.role || 'Boia'})</span>
            </div>
            <div style=\"display:flex;align-items:center;gap:12px;\">
              <span style=\"font-family:monospace;font-size:0.85rem;\">${(r.battery_voltage || 0).toFixed(2)}V</span>
              <strong style=\"color:${bCol};width:42px;text-align:right;\">${bp}%</strong>
              <div class=\"progress-bg\" style=\"width:60px;height:10px;margin:0;\">
                <div class=\"progress-bar\" style=\"width:${bp}%;background:${bCol};\"></div>
              </div>
            </div>
          </div>
        `;
      });
      if (batListHtml) document.getElementById('fleetBatteryList').innerHTML = batListHtml;
      renderBaseDriftAlerts(currentRoversData);

      // Marcadores do Mapa
      if (!isDragging && map) {
        if (Array.isArray(data.circuit_buoys)) {
          renderCircuitOnMap(data.circuit_buoys);
        }

        const activeRoverIds = new Set(currentRoversData.map(r => String(r.id)));
        Object.keys(roverMarkers).forEach(k => {
          if (!activeRoverIds.has(String(k))) {
            map.removeLayer(roverMarkers[k]);
            delete roverMarkers[k];
          }
        });
        Object.keys(targetMarkers).forEach(k => {
          if (!activeRoverIds.has(String(k))) {
            map.removeLayer(targetMarkers[k]);
            delete targetMarkers[k];
          }
        });
        Object.keys(targetLines).forEach(k => {
          if (!activeRoverIds.has(String(k))) {
            map.removeLayer(targetLines[k]);
            delete targetLines[k];
          }
        });
        Object.keys(roverRouteLines).forEach(k => {
          if (!activeRoverIds.has(String(k))) {
            map.removeLayer(roverRouteLines[k]);
            delete roverRouteLines[k];
          }
        });
        Object.keys(roverRouteWps).forEach(k => {
          if (!activeRoverIds.has(String(k))) {
            roverRouteWps[k].forEach(m => map.removeLayer(m));
            delete roverRouteWps[k];
          }
        });
        Object.keys(watchCircles).forEach(k => {
          if (!activeRoverIds.has(String(k))) {
            map.removeLayer(watchCircles[k]);
            delete watchCircles[k];
          }
        });

        let validCoords = [];
        currentRoversData.forEach(r => {
          const isSel = (r.id === selectedRoverId);
          const hasFix = (r.lat !== 0 || r.lng !== 0);
          if (!hasFix) {
            updateRoverTargetDisplay(r);
            updateRoverRouteDisplay(r);
            return;
          }

          const latLng = [r.lat, r.lng];
          validCoords.push(latLng);

          const icon = L.divIcon({
            html: createRoverIconHtml(r, isSel),
            className: 'custom-rover-icon',
            iconSize: [38, 38],
            iconAnchor: [19, 19]
          });

          if (!roverMarkers[r.id]) {
            const marker = L.marker(latLng, { icon: icon, draggable: true, autoPan: true, zIndexOffset: isSel ? 1000 : 500 }).addTo(map);

            marker.on('dragstart', () => {
              isDragging = true;
              selectedRoverId = r.id;
              document.getElementById('dragHintText').innerText = `Arrasta ${r.code || ('R' + r.id)} para novo alvo...`;
              document.getElementById('dragHint').style.display = 'block';
            });
            marker.on('drag', (e) => {
              const pos = e.target.getLatLng();
              document.getElementById('dragHintText').innerText = `${r.code || ('R' + r.id)} -> ${pos.lat.toFixed(5)}, ${pos.lng.toFixed(5)}`;
              document.getElementById('tgtCoordTxt').innerText = `${pos.lat.toFixed(5)}, ${pos.lng.toFixed(5)} (Novo)`;
              if (targetLines[r.id]) targetLines[r.id].setLatLngs([[r.lat, r.lng], pos]);
            });
            marker.on('dragend', (e) => {
              isDragging = false;
              document.getElementById('dragHint').style.display = 'none';
              const pos = e.target.getLatLng();
              marker.setLatLng([r.lat, r.lng]);
              sendNewCoordinates(r.id, pos.lat, pos.lng);
            });
            marker.on('click', () => {
              if (selectedRoverId !== r.id) changeRover(r.id);
            });

            roverMarkers[r.id] = marker;
          } else {
            roverMarkers[r.id].setLatLng(latLng);
            roverMarkers[r.id].setIcon(icon);
            roverMarkers[r.id].setZIndexOffset(isSel ? 1000 : 500);
          }

          updateRoverTargetDisplay(r);
          updateRoverRouteDisplay(r);
        });

        const hasCircuitCoords = (currentCircuitBuoys || []).some(b => b.lat || b.lng);
        if ((!hasCenteredInitial && (validCoords.length > 0 || hasCircuitCoords)) || forceMapCenter) {
          centerMapOnRovers();
          hasCenteredInitial = true;
        }
      }
    })
    .catch(() => {});

  // 2. Carrega dados de missão persistentes (Regata e Estado)
  fetch('/api/mission')
    .then(r => r.json())
    .then(mdata => {
      currentMissionData = mdata;
      if (mdata.operation_state) {
        updateStateButtons(mdata.operation_state);
      }
      if (mdata.race_id && document.activeElement !== document.getElementById('raceIdInput')) {
        document.getElementById('raceIdInput').value = mdata.race_id;
      }
      const cName = mdata.circuit_name || mdata.mission_name;
      if (cName && document.activeElement !== document.getElementById('missionNameInput')) {
        document.getElementById('missionNameInput').value = cName;
      }
      const cIdBadge = document.getElementById('circuitIdBadge');
      if (cIdBadge) {
        if (mdata.circuit_id && mdata.circuit_id > 0) {
          cIdBadge.innerText = 'Circuito #' + mdata.circuit_id + ' (Portal)';
        } else {
          cIdBadge.innerText = 'Circuito Local';
        }
      }
      if (mdata.rovers && Array.isArray(mdata.rovers)) {
        renderRoversTable(mdata.rovers);
      }
      if (!isDragging && map && Array.isArray(mdata.circuit_buoys)) {
        renderCircuitOnMap(mdata.circuit_buoys);
      }
    })
    .catch(() => {});
}

// Inicialização Geral
document.addEventListener('DOMContentLoaded', () => {
  const hash = (location.hash || '').replace('#', '').toLowerCase();
  if (hash === 'cmd' || hash === 'control' || hash === 'comandos') {
    switchMissionTab('cmd');
  } else if (hash === 'bat' || hash === 'battery' || hash === 'bateria') {
    switchMissionTab('bat');
  } else if (hash === 'setup' || hash === 'regata' || hash === 'fleet' || hash === 'boias') {
    switchMissionTab('setup');
  } else {
    switchMissionTab('map');
  }

  loadAllData(true);
  setInterval(() => {
    if (!isDragging) loadAllData();
  }, 1500);
});

window.addEventListener('hashchange', () => {
  const hash = (location.hash || '').replace('#', '').toLowerCase();
  if (hash === 'cmd' || hash === 'control' || hash === 'comandos') switchMissionTab('cmd');
  else if (hash === 'bat' || hash === 'battery' || hash === 'bateria') switchMissionTab('bat');
  else if (hash === 'setup' || hash === 'regata' || hash === 'fleet' || hash === 'boias') switchMissionTab('setup');
  else if (hash === 'map' || hash === 'gps') switchMissionTab('map');
});
</script>
"""

BASE_PORTAL_CONTENT = """
<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-cloud"></i> Estado da Ligação ao Portal Cloud</span>
    <span id="portalBadge" class="badge" style="background:#065f46;color:#6ee7b7;font-size:0.85rem;">
      <i class="fa-solid fa-circle-check"></i> A verificar...
    </span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    A Base Station efetua polling e telemetria contínua por HTTPS POST com o portal WindDragons (<a href="https://winddragons.app" target="_blank" style="color:var(--primary);text-decoration:none;">https://winddragons.app</a>).
  </p>

  <div class="grid-4">
    <div class="stat-box">
      <div class="stat-label">Estado da Conexão</div>
      <div class="stat-value" id="cloudConnVal" style="color:var(--green);">ONLINE</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Último Código HTTP</div>
      <div class="stat-value" id="cloudHttpVal" style="color:var(--primary);">200 OK</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Sincronizações OK</div>
      <div class="stat-value" id="cloudSuccessVal" style="color:var(--green);">0</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Falhas de Envio</div>
      <div class="stat-value" id="cloudFailVal" style="color:var(--muted);">0</div>
    </div>
  </div>

  <div style="margin-top:16px;" class="grid-2">
    <div class="stat-box">
      <div class="stat-label">Identificador Único (Hardware MAC)</div>
      <div class="stat-value" id="portalMacVal" style="color:var(--primary);font-family:monospace;font-size:1.3rem;">--:--:--:--:--:--</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Nome da Estação Base</div>
      <div class="stat-value" id="portalStationName" style="color:var(--yellow);font-size:1.3rem;">BASE-ALCOCHETE-01</div>
    </div>
  </div>

  <div style="margin-top:16px;" class="stat-box">
    <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;">
      <div class="stat-label"><i class="fa-solid fa-route" style="color:var(--primary);margin-right:4px;"></i> Circuito Atribuído pelo Portal</div>
      <span id="portalCircuitIdBadge" class="badge" style="background:rgba(6,182,212,0.15);color:var(--primary);font-size:0.75rem;">ID: --</span>
    </div>
    <div class="stat-value" id="portalCircuitName" style="font-size:1.25rem;color:var(--green);margin-top:6px;">
      Percurso de Regata
    </div>
  </div>

  <div style="margin-top:16px;" class="stat-box">
    <div class="stat-label">Endpoint de Telemetria & Comandos</div>
    <div class="stat-value" style="font-size:0.95rem;font-family:monospace;color:var(--text);word-break:break-all;">
      https://winddragons.app/api/circuits/station/telemetry
    </div>
  </div>

  <div style="margin-top:16px;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
    <div style="color:var(--muted);font-size:0.8rem;">
      <i class="fa-solid fa-clock"></i> Ciclo de Envio: <strong>3.0 segundos</strong> &bull; <span id="lastSyncAgo">Último envio: a sincronizar...</span>
    </div>
    <button onclick="refreshData()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-rotate"></i> Atualizar Agora
    </button>
  </div>
</div>

<div class="card" id="portalApiKeyCard">
  <div class="card-title">
    <span><i class="fa-solid fa-key" style="color:var(--primary);"></i> Autenticação do Portal (API Key)</span>
    <span id="apiKeyStatusBadge" class="badge" style="background:#334155;color:#cbd5e1;font-size:0.8rem;">
      A verificar...
    </span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:16px;">
    Chave secreta enviada no cabeçalho HTTP <code>X-API-Key</code> em todas as comunicações com o Portal WindDragons. Guardada de forma persistente na memória NVS e no Cartão SD.
  </p>

  <div class="stat-box" id="apiKeyCurrentBox" style="margin-bottom:16px;">
    <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;">
      <div class="stat-label">Chave Atualmente Guardada</div>
      <span id="apiKeyLenVal" style="font-size:0.75rem;color:var(--muted);">--</span>
    </div>
    <div class="stat-value" id="apiKeyMaskedVal" style="font-size:1.05rem;font-family:monospace;color:var(--muted);margin-top:6px;">
      A verificar...
    </div>
  </div>

  <form id="portalApiKeyForm" onsubmit="savePortalApiKey(event)">
    <div class="form-group">
      <label class="stat-label" for="portalApiKeyInput">Nova API Key do Portal</label>
      <div style="display:flex;gap:8px;align-items:center;margin-top:6px;">
        <input type="password" id="portalApiKeyInput" autocomplete="off" spellcheck="false" placeholder="Cole aqui a API Key do Portal WindDragons..." style="margin-top:0;flex:1;font-family:monospace;">
        <button type="button" id="btnToggleApiKey" onclick="toggleApiKeyVisibility()" class="btn btn-secondary" style="padding:10px 14px;" title="Mostrar/Ocultar API Key" aria-label="Mostrar ou ocultar API Key">
          <i id="iconToggleApiKey" class="fa-solid fa-eye"></i>
        </button>
      </div>
    </div>

    <div class="btn-group">
      <button type="submit" id="btnSaveApiKey" class="btn btn-primary">
        <i class="fa-solid fa-floppy-disk"></i> Guardar API Key
      </button>
      <button type="button" id="btnClearApiKey" onclick="clearPortalApiKey()" class="btn btn-danger" style="display:none;">
        <i class="fa-solid fa-trash-can"></i> Remover Chave
      </button>
    </div>
    <div id="apiKeyFeedback" style="margin-top:10px;font-size:0.85rem;min-height:1.2em;"></div>
  </form>
</div>

<div class="card">
  <div class="card-title">
    <span><i class="fa-solid fa-ship"></i> Rovers da Missão (Enviados pelo Portal)</span>
    <span id="activeRoversCount" class="badge" style="background:rgba(255,255,255,0.06);color:var(--muted);">0 Rovers do Portal</span>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:12px;">
    Rovers e bóias atribuídos a esta Estação Base através da plataforma Portal Cloud:
  </p>
  <div style="overflow-x:auto;">
    <table>
      <thead>
        <tr>
          <th>Código</th>
          <th>Nome</th>
          <th>Função (Role)</th>
          <th>Endereço MAC</th>
          <th>Estado</th>
          <th>Coordenadas (GPS)</th>
          <th>Bateria</th>
          <th>Sinal LoRa</th>
        </tr>
      </thead>
      <tbody id="cloudFleetTable">
        <tr>
          <td colspan="8" style="text-align:center;color:var(--muted);padding:32px 16px;">
            <i class="fa-solid fa-inbox" style="font-size:2rem;display:block;margin-bottom:8px;opacity:0.4;"></i>
            <strong style="color:var(--text);font-size:0.95rem;">Nenhum rover enviado pelo Portal ainda.</strong><br>
            <span style="font-size:0.82rem;color:var(--muted);display:inline-block;margin-top:4px;">
              A lista será apresentada automaticamente assim que o portal responder com os rovers atribuídos à missão.
            </span>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</div>

<div class="card" id="portalLastJsonCard">
  <div class="card-title" style="flex-wrap:wrap;gap:8px;">
    <span><i class="fa-solid fa-file-code" style="color:var(--primary);"></i> Última Comunicação JSON do Portal</span>
    <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">
      <span id="lastJsonHttpBadge" class="badge" style="background:#334155;color:#cbd5e1;font-size:0.78rem;">HTTP --</span>
      <span id="lastJsonAgeBadge" class="badge" style="background:rgba(255,255,255,0.06);color:var(--muted);font-size:0.78rem;">Sem dados</span>
    </div>
  </div>
  <p style="color:var(--muted);font-size:0.875rem;margin-bottom:12px;">
    Payload JSON mais recente recebido do Portal WindDragons (RX) e enviado pela Estação Base (TX) para diagnóstico de sincronização:
  </p>

  <div class="btn-group" style="margin-bottom:12px;">
    <button type="button" id="btnJsonTabRx" onclick="setPortalJsonTab('rx')" class="btn btn-primary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-download"></i> Resposta Portal (RX)
    </button>
    <button type="button" id="btnJsonTabTx" onclick="setPortalJsonTab('tx')" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-upload"></i> Pedido Base (TX)
    </button>
    <button type="button" id="btnToggleJsonPause" onclick="togglePortalJsonPause()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-pause"></i> Pausar
    </button>
    <button type="button" id="btnCopyPortalJson" onclick="copyLastPortalJson()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-copy"></i> Copiar JSON
    </button>
    <button type="button" onclick="fetchLastPortalJson(true)" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;">
      <i class="fa-solid fa-rotate"></i> Atualizar
    </button>
  </div>

  <pre id="portalLastJsonPre" style="background:#090e1a;border:1px solid var(--card-border);border-radius:10px;padding:14px;margin:0;max-height:440px;overflow:auto;font-family:ui-monospace,SFMono-Regular,Menlo,Monaco,Consolas,monospace;font-size:0.8rem;line-height:1.45;color:#e2e8f0;white-space:pre-wrap;word-break:break-word;">A aguardar primeira comunicação com o Portal...</pre>
</div>

<script>
let lastSyncTimeMs = 0;

function refreshData() {
  fetch('/api/status')
    .then(r => r.json())
    .then(data => {
      // 1. MAC, Nome da Estação & Circuito
      if (data.station_id || data.mac_address) {
        document.getElementById('portalMacVal').innerText = data.mac_address || data.station_id;
      }
      if (data.station_name) {
        document.getElementById('portalStationName').innerText = data.station_name;
      }
      const cName = data.circuit_name || data.mission_name || (data.cloud && data.cloud.circuit_name);
      const cId = data.circuit_id || (data.cloud && data.cloud.circuit_id) || 0;
      const cNameEl = document.getElementById('portalCircuitName');
      if (cNameEl && cName) {
        cNameEl.innerText = cName;
      }
      const cIdEl = document.getElementById('portalCircuitIdBadge');
      if (cIdEl) {
        cIdEl.innerText = cId > 0 ? ('CIRCUITO #' + cId) : 'SEM ID';
      }

      // 2. Cloud status
      const c = data.cloud;
      const b = document.getElementById('portalBadge');
      const cv = document.getElementById('cloudConnVal');
      const hv = document.getElementById('cloudHttpVal');
      const sv = document.getElementById('cloudSuccessVal');
      const fv = document.getElementById('cloudFailVal');

      if (c) {
        if (c.sync_success) {
          b.className = 'badge';
          b.style.background = '#065f46';
          b.style.color = '#6ee7b7';
          b.innerHTML = '<i class="fa-solid fa-circle-check"></i> SINCRONIZADO (ONLINE)';

          cv.innerText = 'ONLINE';
          cv.style.color = 'var(--green)';

          hv.innerText = (c.last_http_status || 200) + ' OK';
          hv.style.color = 'var(--green)';
        } else if (c.connected) {
          if (c.last_http_status === 401 || c.last_http_status === 403) {
            b.className = 'badge';
            b.style.background = '#7f1d1d';
            b.style.color = '#fca5a5';
            b.innerHTML = '<i class="fa-solid fa-key"></i> ERRO AUTH (API KEY)';

            cv.innerText = 'AUTH ERRO';
            cv.style.color = 'var(--red)';

            hv.innerText = c.last_http_status === 401 ? '401 NÃO AUTORIZADO' : '403 PROIBIDO';
            hv.style.color = 'var(--red)';
          } else {
            b.className = 'badge';
            b.style.background = '#78350f';
            b.style.color = '#fde68a';
            b.innerHTML = '<i class="fa-solid fa-triangle-exclamation"></i> A CONECTAR...';

            cv.innerText = 'A CONECTAR';
            cv.style.color = 'var(--yellow)';

            hv.innerText = c.last_http_status ? (c.last_http_status + ' ERRO') : 'A tentar';
            hv.style.color = 'var(--red)';
          }
        } else {
          b.className = 'badge';
          b.style.background = '#7f1d1d';
          b.style.color = '#fca5a5';
          b.innerHTML = '<i class="fa-solid fa-circle-xmark"></i> DESCONECTADO';

          cv.innerText = 'OFFLINE';
          cv.style.color = 'var(--red)';

          hv.innerText = '--';
          hv.style.color = 'var(--muted)';
        }

        sv.innerText = c.success_count || 0;
        fv.innerText = c.fail_count || 0;
        fv.style.color = (c.fail_count > 0) ? 'var(--red)' : 'var(--muted)';
        
        lastSyncTimeMs = c.last_sync_ms || 0;
      }

      // 2b. Estado da API Key do Portal
      const keyConfigured = (c && typeof c.api_key_configured !== 'undefined')
        ? !!c.api_key_configured
        : !!data.portal_api_key_configured;
      const keyMasked = (c && c.api_key_masked) ? c.api_key_masked : '';
      const keyLen = (c && c.api_key_length) ? c.api_key_length : 0;

      const keyBadge = document.getElementById('apiKeyStatusBadge');
      const keyMaskedEl = document.getElementById('apiKeyMaskedVal');
      const keyLenEl = document.getElementById('apiKeyLenVal');
      const clearBtn = document.getElementById('btnClearApiKey');
      const keyInput = document.getElementById('portalApiKeyInput');

      if (keyBadge) {
        if (keyConfigured) {
          keyBadge.style.background = '#065f46';
          keyBadge.style.color = '#6ee7b7';
          keyBadge.innerHTML = '<i class="fa-solid fa-circle-check"></i> CONFIGURADA';
        } else {
          keyBadge.style.background = '#7f1d1d';
          keyBadge.style.color = '#fca5a5';
          keyBadge.innerHTML = '<i class="fa-solid fa-triangle-exclamation"></i> NÃO CONFIGURADA';
        }
      }
      if (keyMaskedEl) {
        if (keyConfigured) {
          keyMaskedEl.innerText = keyMasked || '****';
          keyMaskedEl.style.color = 'var(--green)';
        } else {
          keyMaskedEl.innerText = 'Nenhuma API Key definida — o Portal pode rejeitar pedidos.';
          keyMaskedEl.style.color = 'var(--yellow)';
        }
      }
      if (keyLenEl) {
        keyLenEl.innerText = keyConfigured ? (keyLen + ' caracteres') : '0 caracteres';
      }
      if (clearBtn) {
        clearBtn.style.display = keyConfigured ? 'inline-flex' : 'none';
      }
      if (keyInput) {
        keyInput.placeholder = keyConfigured
          ? 'Introduza uma nova API Key para substituir a atual...'
          : 'Cole aqui a API Key do Portal WindDragons...';
      }

      // 3. Tabela da Frota do Portal
      const portalRoversReceived = !!data.portal_rovers_received;
      const roversList = (portalRoversReceived && data.rovers) ? data.rovers : [];
      const tbl = document.getElementById('cloudFleetTable');
      const badge = document.getElementById('activeRoversCount');

      if (!portalRoversReceived || !roversList.length) {
        if (tbl) {
          tbl.innerHTML = `<tr>
            <td colspan="8" style="text-align:center;color:var(--muted);padding:32px 16px;">
              <i class="fa-solid fa-inbox" style="font-size:2rem;display:block;margin-bottom:8px;opacity:0.4;"></i>
              <strong style="color:var(--text);font-size:0.95rem;">Nenhum rover enviado pelo Portal ainda.</strong><br>
              <span style="font-size:0.82rem;color:var(--muted);display:inline-block;margin-top:4px;">
                A lista será apresentada automaticamente assim que o portal responder com os rovers atribuídos à missão.
              </span>
            </td>
          </tr>`;
        }
        if (badge) {
          badge.innerText = '0 Rovers do Portal';
          badge.style.background = 'rgba(255,255,255,0.06)';
          badge.style.color = 'var(--muted)';
        }
      } else {
        let activeCount = 0;
        let rows = '';
        roversList.forEach(rov => {
          if (rov.is_online) activeCount++;
          rows += `<tr>
            <td><strong>${rov.code || ('ROVER-' + (rov.id < 10 ? '0' : '') + rov.id)}</strong></td>
            <td>${rov.name || '--'}</td>
            <td><span class="badge" style="background:rgba(59,130,246,0.15);color:var(--primary);">${rov.role || '--'}</span></td>
            <td style="font-family:monospace;font-size:0.85rem;color:var(--muted);">${rov.mac || rov.mac_address || '--'}</td>
            <td><span class="badge" style="background:${rov.is_online ? '#065f46' : '#7f1d1d'};color:${rov.is_online ? '#6ee7b7' : '#fca5a5'};">${rov.is_online ? 'ONLINE' : 'OFFLINE'}</span></td>
            <td>${(rov.lat || 0).toFixed(4)}, ${(rov.lng || 0).toFixed(4)}</td>
            <td><strong style="color:${(rov.battery_pct || 0) < 25 ? 'var(--red)' : 'var(--green)'};">${rov.battery_pct || 0}%</strong> (${(rov.battery_voltage || 0).toFixed(1)}V)</td>
            <td>${rov.rssi || 0} dBm</td>
          </tr>`;
        });
        if (tbl) tbl.innerHTML = rows;
        if (badge) {
          badge.innerText = `${activeCount} / ${roversList.length} Rovers Ativos`;
          badge.style.background = 'rgba(16,185,129,0.15)';
          badge.style.color = 'var(--green)';
        }
      }
    })
    .catch(() => {});
}

function updateTimer() {
  if (lastSyncTimeMs > 0) {
    const el = document.getElementById('lastSyncAgo');
    if (el) el.innerText = 'Último sync: OK (em ciclo contínuo de 3s)';
  }
}

function toggleApiKeyVisibility() {
  const inp = document.getElementById('portalApiKeyInput');
  const icon = document.getElementById('iconToggleApiKey');
  if (!inp) return;
  const show = inp.type === 'password';
  inp.type = show ? 'text' : 'password';
  if (icon) {
    icon.className = show ? 'fa-solid fa-eye-slash' : 'fa-solid fa-eye';
  }
}

function setApiKeyFeedback(msg, isError = false) {
  const fb = document.getElementById('apiKeyFeedback');
  if (!fb) return;
  fb.style.color = isError ? 'var(--red)' : 'var(--green)';
  fb.innerText = msg;
}

function savePortalApiKey(e) {
  e.preventDefault();
  const inp = document.getElementById('portalApiKeyInput');
  const btn = document.getElementById('btnSaveApiKey');
  const key = (inp ? inp.value : '').replace(/[\\r\\n]+/g, '').trim();
  if (!key) {
    setApiKeyFeedback('Introduza uma API Key válida antes de guardar.', true);
    if (typeof showToast === 'function') showToast('Introduza uma API Key válida', true);
    return;
  }
  if (btn) btn.disabled = true;
  fetch('/api/portal/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ api_key: key })
  })
    .then(r => r.json())
    .then(d => {
      if (d.success) {
        if (inp) {
          inp.value = '';
          inp.type = 'password';
        }
        const icon = document.getElementById('iconToggleApiKey');
        if (icon) icon.className = 'fa-solid fa-eye';
        setApiKeyFeedback(d.message || 'API Key guardada com sucesso!');
        if (typeof showToast === 'function') showToast(d.message || 'API Key guardada!');
        refreshData();
        setTimeout(refreshData, 1500);
      } else {
        setApiKeyFeedback(d.message || 'Erro ao guardar API Key.', true);
        if (typeof showToast === 'function') showToast(d.message || 'Erro ao guardar API Key', true);
      }
    })
    .catch(() => {
      setApiKeyFeedback('Erro de comunicação com a Estação Base.', true);
      if (typeof showToast === 'function') showToast('Erro de comunicação', true);
    })
    .finally(() => {
      if (btn) btn.disabled = false;
    });
}

function clearPortalApiKey() {
  if (!confirm('Tem a certeza que deseja remover a API Key do Portal?')) return;
  const btn = document.getElementById('btnClearApiKey');
  if (btn) btn.disabled = true;
  fetch('/api/portal/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ api_key: '', clear: true })
  })
    .then(r => r.json())
    .then(d => {
      if (d.success) {
        const inp = document.getElementById('portalApiKeyInput');
        if (inp) inp.value = '';
        setApiKeyFeedback(d.message || 'API Key removida.');
        if (typeof showToast === 'function') showToast(d.message || 'API Key removida');
        refreshData();
      } else {
        setApiKeyFeedback(d.message || 'Erro ao remover API Key.', true);
      }
    })
    .catch(() => {
      setApiKeyFeedback('Erro de comunicação com a Estação Base.', true);
    })
    .finally(() => {
      if (btn) btn.disabled = false;
    });
}

setInterval(refreshData, 1500);
setInterval(updateTimer, 1000);
setInterval(() => fetchLastPortalJson(false), 3000);
document.addEventListener('DOMContentLoaded', () => {
  refreshData();
  fetchLastPortalJson(true);
});

let lastPortalJsonData = null;
let portalJsonTab = 'rx';
let portalJsonPaused = false;
let lastRenderedJsonText = '';

function formatPrettyJson(raw) {
  if (!raw || !raw.trim()) {
    return portalJsonTab === 'tx'
      ? 'Ainda não foi enviado nenhum pedido JSON para o Portal.'
      : 'Ainda não foi recebida nenhuma resposta JSON do Portal.';
  }
  try {
    return JSON.stringify(JSON.parse(raw), null, 2);
  } catch (e) {
    return raw;
  }
}

function setPortalJsonTab(tab) {
  portalJsonTab = tab;
  const rxBtn = document.getElementById('btnJsonTabRx');
  const txBtn = document.getElementById('btnJsonTabTx');
  if (rxBtn && txBtn) {
    rxBtn.className = tab === 'rx' ? 'btn btn-primary' : 'btn btn-secondary';
    txBtn.className = tab === 'tx' ? 'btn btn-primary' : 'btn btn-secondary';
  }
  renderLastPortalJson(true);
}

function togglePortalJsonPause() {
  portalJsonPaused = !portalJsonPaused;
  const btn = document.getElementById('btnToggleJsonPause');
  if (btn) {
    btn.innerHTML = portalJsonPaused
      ? '<i class="fa-solid fa-play"></i> Retomar'
      : '<i class="fa-solid fa-pause"></i> Pausar';
  }
}

function renderLastPortalJson(force = false) {
  const pre = document.getElementById('portalLastJsonPre');
  if (!pre || !lastPortalJsonData) return;
  const raw = portalJsonTab === 'tx'
    ? (lastPortalJsonData.request_json || '')
    : (lastPortalJsonData.response_json || '');
  const formatted = formatPrettyJson(raw);
  if (force || formatted !== lastRenderedJsonText) {
    pre.textContent = formatted;
    lastRenderedJsonText = formatted;
  }
}

function fetchLastPortalJson(force = false) {
  if (portalJsonPaused && !force) return;
  fetch('/api/portal/last_json')
    .then(r => r.json())
    .then(d => {
      lastPortalJsonData = d;
      const httpBadge = document.getElementById('lastJsonHttpBadge');
      const ageBadge = document.getElementById('lastJsonAgeBadge');
      if (httpBadge) {
        const code = d.http_status || 0;
        if (code === 200 || code === 201) {
          httpBadge.style.background = '#065f46';
          httpBadge.style.color = '#6ee7b7';
          httpBadge.innerText = 'HTTP ' + code + ' OK';
        } else if (code !== 0) {
          httpBadge.style.background = '#7f1d1d';
          httpBadge.style.color = '#fca5a5';
          httpBadge.innerText = 'HTTP ' + code;
        } else {
          httpBadge.style.background = '#334155';
          httpBadge.style.color = '#cbd5e1';
          httpBadge.innerText = 'HTTP --';
        }
      }
      if (ageBadge) {
        if (d.last_response_ms > 0 && d.uptime_ms >= d.last_response_ms) {
          const sec = Math.floor((d.uptime_ms - d.last_response_ms) / 1000);
          ageBadge.innerText = sec <= 1 ? 'Agora mesmo' : ('Há ' + sec + 's');
        } else {
          ageBadge.innerText = 'Sem dados';
        }
      }
      renderLastPortalJson(force);
    })
    .catch(() => {});
}

function copyLastPortalJson() {
  const pre = document.getElementById('portalLastJsonPre');
  if (!pre) return;
  const text = pre.textContent || '';
  const done = () => {
    if (typeof showToast === 'function') showToast('JSON copiado para a área de transferência!');
  };
  if (navigator.clipboard && navigator.clipboard.writeText) {
    navigator.clipboard.writeText(text).then(done).catch(() => fallbackCopyText(text, done));
  } else {
    fallbackCopyText(text, done);
  }
}

function fallbackCopyText(text, onDone) {
  const ta = document.createElement('textarea');
  ta.value = text;
  ta.style.position = 'fixed';
  ta.style.opacity = '0';
  document.body.appendChild(ta);
  ta.select();
  try {
    document.execCommand('copy');
    if (onDone) onDone();
  } catch (e) {}
  document.body.removeChild(ta);
}
</script>
"""


def _extract_between(src, start_str, end_str):
    s = src.find(start_str)
    if s == -1:
        return ""
    if not end_str:
        return src[s:]
    e = src.find(end_str, s)
    return src[s:e] if e != -1 else src[s:]

CFG_BACK_BAR = """
<div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;background:var(--card);border:1px solid var(--card-border);border-radius:12px;padding:12px 16px;margin-bottom:16px;box-shadow:var(--card-shadow);">
  <a href="/config" class="btn btn-secondary" style="text-decoration:none;display:inline-flex;align-items:center;gap:8px;font-weight:700;">
    <i class="fa-solid fa-arrow-left"></i> Voltar ao Menu de Configurações
  </a>
  <div id="statusMsg" style="display:none;padding:8px 14px;border-radius:8px;font-size:0.88rem;font-weight:600;"></div>
</div>
"""

ROVER_CFG_MENU_CONTENT = """
<div class="card">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
    <span><i class="fa-solid fa-gear" style="color:var(--primary);"></i> Menu de Configurações do Rover</span>
    <span id="menuSdBadge" class="badge" style="background:#064e3b;color:#a7f3d0;border:1px solid #059669;"><i class="fa-solid fa-sd-card"></i> MicroSD Ativo</span>
  </div>
  <p style="color:var(--muted);font-size:0.88rem;margin-bottom:14px;">
    Selecione abaixo o módulo que pretende configurar ou testar. Cada painel abre numa página leve dedicada servida diretamente do cartão MicroSD.
  </p>
  <div class="grid-4">
    <div class="stat-box">
      <div class="stat-label">ID Ativo</div>
      <div class="stat-value" id="summaryId" style="color:var(--primary);">ROVER-03</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Proa BNO055</div>
      <div class="stat-value" id="summaryHeading" style="color:var(--green);">0.0°</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Motor ESC</div>
      <div class="stat-value" id="summaryMotorInv" style="color:var(--yellow);font-size:1.05rem;">NORMAL</div>
    </div>
    <div class="stat-box">
      <div class="stat-label">Firmware (M / C6)</div>
      <div class="stat-value" id="summaryFw" style="font-size:0.95rem;color:var(--text);">v2.1.0</div>
    </div>
  </div>
</div>

<div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:14px;">
  <!-- 1. Wizard Teste de Navegação & RTL -->
  <a href="/cfg_nav_wizard.html" class="card" style="text-decoration:none;color:inherit;border:2px solid #eab308;margin-bottom:0;display:flex;flex-direction:column;justify-content:space-between;transition:transform 0.2s;">
    <div>
      <div class="card-title" style="color:#facc15;margin-bottom:8px;">
        <span><i class="fa-solid fa-route"></i> 1. Wizard Teste Navegação &amp; RTL</span>
        <span class="badge" style="background:#713f12;color:#fef08a;border:1px solid #eab308;">5 PASSOS</span>
      </div>
      <p style="color:var(--muted);font-size:0.86rem;margin-bottom:12px;">
        Teste guiado com o <b>drone todo montado</b> antes de ir para a água: Sentido do Motor ESC, Teste de Avanço (+25% 1s), Passos 1 a 5 em letra grande e relatório automático no SD (<code>/nav_test_wizard.txt</code>).
      </p>
    </div>
    <div style="color:#facc15;font-weight:800;font-size:0.9rem;display:flex;align-items:center;justify-content:space-between;">
      <span>Abrir Wizard de Teste</span>
      <i class="fa-solid fa-arrow-right"></i>
    </div>
  </a>

  <!-- 2. Bússola GY-BNO055 & Calibrar Norte -->
  <a href="/cfg_bussola.html" class="card" style="text-decoration:none;color:inherit;border:1px solid #06b6d4;margin-bottom:0;display:flex;flex-direction:column;justify-content:space-between;">
    <div>
      <div class="card-title" style="color:#38bdf8;margin-bottom:8px;">
        <span><i class="fa-solid fa-compass"></i> 2. Bússola GY-BNO055 &amp; Norte</span>
        <span class="badge" style="background:#0c4a6e;color:#bae6fd;">9-DOF NDOF</span>
      </div>
      <p style="color:var(--muted);font-size:0.86rem;margin-bottom:12px;">
        Rosa dos Ventos ao vivo, Inclinómetro 3D (Roll &amp; Pitch), estado de calibração Bosch (0/3 a 3/3), botão <b>Alinhar Proa = 0.0° (Norte Garmin)</b> e Offset manual.
      </p>
    </div>
    <div style="color:#38bdf8;font-weight:800;font-size:0.9rem;display:flex;align-items:center;justify-content:space-between;">
      <span>Calibrar Bússola</span>
      <i class="fa-solid fa-arrow-right"></i>
    </div>
  </a>

  <!-- 3. Motor ESC, Cremalheira, Âncora & Joystick -->
  <a href="/cfg_atuadores.html" class="card" style="text-decoration:none;color:inherit;border:1px solid #10b981;margin-bottom:0;display:flex;flex-direction:column;justify-content:space-between;">
    <div>
      <div class="card-title" style="color:#34d399;margin-bottom:8px;">
        <span><i class="fa-solid fa-gears"></i> 3. Motor ESC, Cremalheira &amp; Âncora</span>
        <span class="badge" style="background:#064e3b;color:#a7f3d0;">MECÂNICA</span>
      </div>
      <p style="color:var(--muted);font-size:0.86rem;margin-bottom:12px;">
        Inverter direção de propulsão do Motor ESC, calibrar ângulos do Servo da Cremalheira (Encosto/Livre), diâmetro/pulsos Hall do tambor da âncora e Joystick físico.
      </p>
    </div>
    <div style="color:#34d399;font-weight:800;font-size:0.9rem;display:flex;align-items:center;justify-content:space-between;">
      <span>Configurar Atuadores</span>
      <i class="fa-solid fa-arrow-right"></i>
    </div>
  </a>

  <!-- 4. Identidade, Ecrã LCD & Wi-Fi AP -->
  <a href="/cfg_geral.html" class="card" style="text-decoration:none;color:inherit;border:1px solid #3b82f6;margin-bottom:0;display:flex;flex-direction:column;justify-content:space-between;">
    <div>
      <div class="card-title" style="color:#60a5fa;margin-bottom:8px;">
        <span><i class="fa-solid fa-id-card"></i> 4. Identidade, Ecrã LCD &amp; AP</span>
        <span class="badge" style="background:#1e3a8a;color:#bfdbfe;">SISTEMA</span>
      </div>
      <p style="color:var(--muted);font-size:0.86rem;margin-bottom:12px;">
        ID do Rover (1 a 254), Endereço MAC de hardware, Brilho do ecrã LCD ST7789 (5% a 100%) e Nome/Password do Ponto de Acesso Wi-Fi local (AP).
      </p>
    </div>
    <div style="color:#60a5fa;font-weight:800;font-size:0.9rem;display:flex;align-items:center;justify-content:space-between;">
      <span>Abrir Identidade &amp; Ecrã</span>
      <i class="fa-solid fa-arrow-right"></i>
    </div>
  </a>

  <!-- 5. Iluminação Náutica WS2812B & LED RGB C6 -->
  <a href="/cfg_leds.html" class="card" style="text-decoration:none;color:inherit;border:1px solid #a855f7;margin-bottom:0;display:flex;flex-direction:column;justify-content:space-between;">
    <div>
      <div class="card-title" style="color:#c084fc;margin-bottom:8px;">
        <span><i class="fa-solid fa-lightbulb"></i> 5. LEDs Náuticos &amp; LED RGB C6</span>
        <span class="badge" style="background:#3b0764;color:#e9d5ff;">WS2812B</span>
      </div>
      <p style="color:var(--muted);font-size:0.86rem;margin-bottom:12px;">
        Fita de LEDs WS2812B (GPIO 19), combinação de animações náuticas por modo de operação (0 a 6) e cores/brilho do LED RGB onboard do C6 (GPIO 8).
      </p>
    </div>
    <div style="color:#c084fc;font-weight:800;font-size:0.9rem;display:flex;align-items:center;justify-content:space-between;">
      <span>Configurar Iluminação</span>
      <i class="fa-solid fa-arrow-right"></i>
    </div>
  </a>

  <!-- 6. Rádio LoRa 433 MHz & Consola de Sistema -->
  <a href="/cfg_lora_console.html" class="card" style="text-decoration:none;color:inherit;border:1px solid #f59e0b;margin-bottom:0;display:flex;flex-direction:column;justify-content:space-between;">
    <div>
      <div class="card-title" style="color:#fbbf24;margin-bottom:8px;">
        <span><i class="fa-solid fa-satellite-dish"></i> 6. Rádio LoRa 433MHz &amp; Consola</span>
        <span class="badge" style="background:#78350f;color:#fde68a;">TELEMETRIA</span>
      </div>
      <p style="color:var(--muted);font-size:0.86rem;margin-bottom:12px;">
        Diagnóstico do transceiver SX1278 433 MHz (RSSI, SNR, pacotes enviados/recebidos) e Consola de Logs UART/NMEA em tempo real.
      </p>
    </div>
    <div style="color:#fbbf24;font-weight:800;font-size:0.9rem;display:flex;align-items:center;justify-content:space-between;">
      <span>Abrir LoRa &amp; Consola</span>
      <i class="fa-solid fa-arrow-right"></i>
    </div>
  </a>

  <!-- 7. Atualização de Firmware OTA Dual ESP32-C6 -->
  <a href="/cfg_ota.html" class="card" style="text-decoration:none;color:inherit;border:1px solid #ec4899;margin-bottom:0;display:flex;flex-direction:column;justify-content:space-between;">
    <div>
      <div class="card-title" style="color:#f472b6;margin-bottom:8px;">
        <span><i class="fa-solid fa-cloud-arrow-up"></i> 7. Firmware OTA &amp; /config.json</span>
        <span class="badge" style="background:#831843;color:#fbcfe8;">DUAL C6</span>
      </div>
      <p style="color:var(--muted);font-size:0.86rem;margin-bottom:12px;">
        Atualização Over-The-Air (OTA) para o Coprocessador C6 e Master Lafvin (<code>rover_firmware.zip</code> ou <code>.bin</code>) e gestão do ficheiro <code>/config.json</code>.
      </p>
    </div>
    <div style="color:#f472b6;font-weight:800;font-size:0.9rem;display:flex;align-items:center;justify-content:space-between;">
      <span>Atualizar Firmware</span>
      <i class="fa-solid fa-arrow-right"></i>
    </div>
  </a>
</div>

<script>
function refreshConfigHub() {
  fetch('/api/rover/config').then(r => r.json()).then(d => {
    const id = d.rover_id || 1;
    const idEl = document.getElementById('summaryId');
    if (idEl) idEl.innerText = 'ROVER-' + (id < 10 ? '0' : '') + id;
    const mEl = document.getElementById('summaryMotorInv');
    if (mEl) {
      const inv = !!d.motor_inverted;
      mEl.innerText = inv ? 'INVERTIDO (REV)' : 'NORMAL (PADRÃO)';
      mEl.style.color = inv ? '#fb923c' : '#34d399';
    }
    const fwEl = document.getElementById('summaryFw');
    if (fwEl) fwEl.innerText = (d.version_lafvin || '--') + ' / ' + (d.version_c6 || '--');
    const sdEl = document.getElementById('menuSdBadge');
    if (sdEl) {
      sdEl.innerHTML = d.sd_ready ? '<i class="fa-solid fa-sd-card"></i> MicroSD: /config.json' : '<i class="fa-solid fa-microchip"></i> Apenas NVS';
    }
  }).catch(() => {});
  fetch('/api/status').then(r => r.json()).then(d => {
    if (d && d.gps) {
      const h = (d.gps.compass_heading !== undefined) ? d.gps.compass_heading : (d.gps.heading || 0);
      const hEl = document.getElementById('summaryHeading');
      if (hEl) hEl.innerText = h.toFixed(1) + '° (Off ' + ((d.gps.compass_offset||0)>=0?'+':'') + (d.gps.compass_offset||0).toFixed(0) + '°)';
    }
  }).catch(() => {});
}
document.addEventListener('DOMContentLoaded', () => {
  refreshConfigHub();
  setInterval(refreshConfigHub, 2000);
});
</script>
"""

ROVER_CFG_NAV_WIZARD_CONTENT = CFG_BACK_BAR + """
<div class="card" style="border:2px solid #eab308;" id="navWizardCard">
  <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
    <span><i class="fa-solid fa-route" style="color:#facc15;"></i> Wizard de Teste de Navegação, Bússola &amp; RTL (5 Passos — Drone Montado)</span>
    <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
      <span id="nwRunBadge" class="badge" style="background:#1e293b;color:#38bdf8;border:1px solid #0284c7;">TESTE PRONTO</span>
      <span id="nwStepBadge" class="badge" style="background:#713f12;color:#fef08a;border:1px solid #eab308;">PASSO 1 / 5</span>
    </div>
  </div>
  <p style="color:var(--muted);font-size:0.88rem;margin-bottom:14px;">
    Execute o <b>teste completo de 5 passos no telemóvel</b> com o Rover totalmente montado e fechado antes de o colocar na água.
    Em cada passo, siga a instrução em letra grande e toque em <b>GRAVAR PASSO</b> — no final o relatório completo é gravado automaticamente no cartão SD (<code>/nav_test_wizard.txt</code> e <code>/nav_test_history.csv</code>) e mostrado abaixo para copiar ou descarregar.
  </p>

  <!-- Bloco A: Sentido de Propulsão do Motor ESC + Teste Rápido (+25% 1s) -->
  <div style="background:rgba(15,23,42,0.75);border:1px solid #334155;border-radius:10px;padding:12px 14px;margin-bottom:14px;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:12px;">
    <div>
      <div class="stat-label" style="font-size:0.78rem;">SENTIDO DE PROPULSÃO DO MOTOR ESC (MANUAL &amp; RTL):</div>
      <div style="display:flex;align-items:center;gap:10px;margin-top:4px;">
        <span id="nwMotorDirTxt" style="font-size:1.25rem;font-weight:800;color:#34d399;">NORMAL (PADRÃO)</span>
        <span id="nwMotorPwmTxt" class="badge" style="background:#090d16;color:#38bdf8;border:1px solid #1e293b;font-family:monospace;">+100% -> 2000 us</span>
      </div>
    </div>
    <div class="btn-group">
      <button type="button" onclick="nwToggleMotorInvert()" class="btn btn-secondary" style="background:#1e293b;border:1px solid #f59e0b;color:#fde68a;font-weight:700;">
        <i class="fa-solid fa-arrows-rotate"></i> Alternar Sentido (Normal / Invertido)
      </button>
      <button type="button" onclick="nwTestMotorForward()" class="btn btn-primary" style="background:#059669;color:#fff;font-weight:700;">
        <i class="fa-solid fa-play"></i> Testar Frente (+25% por 1 seg)
      </button>
    </div>
  </div>

  <!-- Bloco B: Barra dos 5 Passos (P1..P5) -->
  <div style="display:grid;grid-template-columns:repeat(5,1fr);gap:8px;margin-bottom:14px;" id="nwStepsGrid">
    <div id="nwPill_0" style="background:#090d16;border:2px solid #334155;border-radius:10px;padding:10px 6px;text-align:center;font-weight:800;font-size:0.88rem;color:#94a3b8;">P1: NORTE</div>
    <div id="nwPill_1" style="background:#090d16;border:2px solid #334155;border-radius:10px;padding:10px 6px;text-align:center;font-weight:800;font-size:0.88rem;color:#94a3b8;">P2: +90° DIR</div>
    <div id="nwPill_2" style="background:#090d16;border:2px solid #334155;border-radius:10px;padding:10px 6px;text-align:center;font-weight:800;font-size:0.88rem;color:#94a3b8;">P3: 180° SUL</div>
    <div id="nwPill_3" style="background:#090d16;border:2px solid #334155;border-radius:10px;padding:10px 6px;text-align:center;font-weight:800;font-size:0.88rem;color:#94a3b8;">P4: ANDAR</div>
    <div id="nwPill_4" style="background:#090d16;border:2px solid #334155;border-radius:10px;padding:10px 6px;text-align:center;font-weight:800;font-size:0.88rem;color:#94a3b8;">P5: HOME</div>
  </div>

  <!-- Bloco C: Painel de Alta Visibilidade da Instrução Atual + 2 Cartões Gigantes -->
  <div style="background:#090d16;border:2px solid #0284c7;border-radius:12px;padding:16px;margin-bottom:14px;" id="nwLiveBox">
    <div id="nwStepTitle" style="font-size:1.35rem;font-weight:900;color:#facc15;letter-spacing:0.3px;margin-bottom:6px;">1/5: APONTAR PROA PARA NORTE (0°)</div>
    <div id="nwStepInstr" style="font-size:1.05rem;color:#e2e8f0;margin-bottom:14px;">Segure o Rover montado no ponto HOME com a PROA apontada para o NORTE (0° pelo Garmin) e aguarde alinhamento.</div>

    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(150px,1fr));gap:12px;margin-bottom:14px;">
      <div id="nwBigCardLeft" style="background:rgba(15,23,42,0.9);border:2px solid #06b6d4;border-radius:12px;padding:14px;text-align:center;">
        <div id="nwBigLblLeft" style="font-size:0.9rem;font-weight:700;color:#94a3b8;text-transform:uppercase;">PROA ATUAL</div>
        <div id="nwBigValLeft" style="font-size:2.7rem;font-weight:900;color:#38bdf8;line-height:1.15;margin-top:4px;">0°</div>
        <div id="nwBigSubLeft" style="font-size:0.82rem;color:#94a3b8;margin-top:4px;">Raw: 0.0° | Off: 0.0°</div>
      </div>
      <div id="nwBigCardRight" style="background:rgba(15,23,42,0.9);border:2px solid #eab308;border-radius:12px;padding:14px;text-align:center;">
        <div id="nwBigLblRight" style="font-size:0.9rem;font-weight:700;color:#94a3b8;text-transform:uppercase;">ALVO ESPERADO</div>
        <div id="nwBigValRight" style="font-size:2.7rem;font-weight:900;color:#facc15;line-height:1.15;margin-top:4px;">0° N</div>
        <div id="nwBigSubRight" style="font-size:0.82rem;color:#94a3b8;margin-top:4px;">GPS: 0 sats</div>
      </div>
    </div>

    <div style="display:flex;flex-wrap:wrap;gap:10px;">
      <button type="button" id="nwBtnRecord" onclick="nwRecordStep()" class="btn btn-primary" style="flex:2;min-width:220px;padding:16px 20px;font-size:1.18rem;font-weight:900;background:#059669;color:#fff;border-radius:10px;justify-content:center;">
        <i class="fa-solid fa-circle-check"></i> GRAVAR PASSO 1/5
      </button>
      <button type="button" onclick="cfgZeroCompass()" class="btn btn-secondary" style="flex:1;min-width:170px;padding:14px 16px;font-size:0.95rem;font-weight:700;background:#0284c7;color:#fff;border-radius:10px;justify-content:center;">
        <i class="fa-solid fa-compass-drafting"></i> Calibrar Norte = 0°
      </button>
      <button type="button" onclick="nwResetWizard()" class="btn btn-secondary" style="padding:14px 16px;font-size:0.95rem;font-weight:700;border-radius:10px;justify-content:center;">
        <i class="fa-solid fa-rotate-left"></i> Reiniciar (Passo 1)
      </button>
    </div>
  </div>

  <!-- Bloco D: Resumo dos Passos & Relatório Completo (/nav_test_wizard.txt) -->
  <div id="nwSummaryBox" style="background:rgba(15,23,42,0.65);border:1px solid #334155;border-radius:10px;padding:14px;">
    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;margin-bottom:10px;">
      <div class="stat-label" style="font-size:0.88rem;color:#f8fafc;">
        <i class="fa-solid fa-clipboard-check" style="color:#10b981;"></i> Diagnóstico &amp; Relatório Guardado no SD (<code>/nav_test_wizard.txt</code>):
      </div>
      <div class="btn-group">
        <button type="button" onclick="nwLoadReportText()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-arrows-rotate"></i> Atualizar Relatório</button>
        <button type="button" onclick="nwCopyReport()" class="btn btn-secondary" style="padding:6px 12px;font-size:0.8rem;"><i class="fa-solid fa-copy"></i> Copiar Texto</button>
        <a href="/api/nav_wizard" target="_blank" download="nav_test_wizard.txt" class="btn btn-primary" style="padding:6px 12px;font-size:0.8rem;text-decoration:none;"><i class="fa-solid fa-download"></i> Descarregar .TXT</a>
      </div>
    </div>
    <div id="nwDiagBanner" style="display:none;padding:12px;border-radius:8px;margin-bottom:10px;font-weight:800;font-size:1rem;"></div>
    <pre id="nwReportPre" style="background:#020617;color:#a7f3d0;border:1px solid #1e293b;border-radius:8px;padding:12px;font-size:0.78rem;max-height:320px;overflow:auto;white-space:pre-wrap;margin:0;font-family:monospace;">Clique em "Atualizar Relatório" ou conclua os 5 passos do Wizard para ver o relatório completo aqui.</pre>
  </div>
</div>

<script>
function showStatus(msg, isErr = false) {
  const d = document.getElementById('statusMsg');
  if (!d) return;
  d.style.display = 'block';
  d.style.background = isErr ? '#450a0a' : '#064e3b';
  d.style.color = isErr ? '#fecaca' : '#a7f3d0';
  d.innerHTML = (isErr ? '<i class="fa-solid fa-triangle-exclamation"></i> ' : '<i class="fa-solid fa-circle-check"></i> ') + msg;
  setTimeout(() => { d.style.display = 'none'; }, 4000);
}
function cfgZeroCompass() {
  fetch('/api/compass/calibrate', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ zero: true })
  }).then(r => r.json()).then(res => {
    showStatus(res.msg || 'Proa atual definida como 0.0° (Norte)!');
    setTimeout(pollNavWizardState, 200);
  }).catch(() => {});
}
const NW_TITLES = [
  '1/5: APONTAR PROA PARA NORTE (0°)',
  '2/5: RODAR +90° PARA A DIREITA (ESTE)',
  '3/5: RODAR 180° PARA SUL (OPOSTO P1)',
  '4/5: CAMINHAR EM FRENTE (6 a 15 m)',
  '5/5: APONTAR PROA DIRETA PARA O HOME'
];
const NW_INSTR = [
  '1. Segure o Rover montado no ponto HOME com a PROA apontada para NORTE (0° pelo Garmin) e clique em GRAVAR PASSO 1/5.',
  '2. No mesmo local, rode o Rover +90° no sentido horário (para a Direita / Este) e clique em GRAVAR PASSO 2/5.',
  '3. No mesmo local, dê meia-volta (180° Sul, sentido oposto ao Passo 1) e clique em GRAVAR PASSO 3/5.',
  '4. Caminhe 6 a 15 metros em frente mantendo a PROA apontada no sentido da caminhada, pare e clique em GRAVAR PASSO 4/5.',
  '5. No ponto afastado, vire 180° apontando a PROA diretamente para o ponto de partida (HOME) e clique em CONCLUIR & GUARDAR NO SD.'
];
const NW_PILLS = ['P1: NORTE', 'P2: +90° DIR', 'P3: 180° SUL', 'P4: ANDAR', 'P5: HOME'];
let nwLastLoadedRun = 0;

function renderNavWizardUI(st) {
  if (!st) return;
  const step = st.step ?? 0;
  const inv = !!st.motor_inverted;
  const mTxt = document.getElementById('nwMotorDirTxt');
  if (mTxt) {
    mTxt.innerText = inv ? 'INVERTIDO (REVERSO)' : 'NORMAL (PADRÃO)';
    mTxt.style.color = inv ? '#fb923c' : '#34d399';
  }
  const mPwm = document.getElementById('nwMotorPwmTxt');
  if (mPwm) mPwm.innerText = inv ? '+100% -> 1000 us' : '+100% -> 2000 us';
  const rb = document.getElementById('nwRunBadge');
  if (rb) rb.innerText = st.run_id ? ('RUN #' + st.run_id + (st.sd_saved ? ' • SD OK' : '')) : 'TESTE PRONTO';
  const sb = document.getElementById('nwStepBadge');
  if (sb) {
    if (step < 5) {
      sb.innerText = 'PASSO ' + (step + 1) + ' / 5';
      sb.style.background = '#713f12';
      sb.style.color = '#fef08a';
      sb.style.borderColor = '#eab308';
    } else {
      sb.innerText = st.overall_pass ? 'CONCLUÍDO: APROVADO' : 'CONCLUÍDO: REVER';
      sb.style.background = st.overall_pass ? '#064e3b' : '#7c2d12';
      sb.style.color = st.overall_pass ? '#a7f3d0' : '#fed7aa';
      sb.style.borderColor = st.overall_pass ? '#10b981' : '#f97316';
    }
  }
  for (let i = 0; i < 5; i++) {
    const p = document.getElementById('nwPill_' + i);
    if (!p) continue;
    const sObj = (st.steps && st.steps[i]) ? st.steps[i] : null;
    if (i < step && sObj && sObj.recorded) {
      p.style.background = sObj.step_pass ? '#065f46' : '#7f1d1d';
      p.style.borderColor = sObj.step_pass ? '#10b981' : '#ef4444';
      p.style.color = '#fff';
      p.innerText = (sObj.step_pass ? '✓ ' : '✗ ') + NW_PILLS[i];
    } else if (i === step && step < 5) {
      p.style.background = '#713f12';
      p.style.borderColor = '#facc15';
      p.style.color = '#fef08a';
      p.innerText = '▶ ' + NW_PILLS[i];
    } else {
      p.style.background = '#090d16';
      p.style.borderColor = '#334155';
      p.style.color = '#94a3b8';
      p.innerText = NW_PILLS[i];
    }
  }
  const tEl = document.getElementById('nwStepTitle');
  const iEl = document.getElementById('nwStepInstr');
  const box = document.getElementById('nwLiveBox');
  const lLbl = document.getElementById('nwBigLblLeft');
  const lVal = document.getElementById('nwBigValLeft');
  const lSub = document.getElementById('nwBigSubLeft');
  const lCard = document.getElementById('nwBigCardLeft');
  const rLbl = document.getElementById('nwBigLblRight');
  const rVal = document.getElementById('nwBigValRight');
  const rSub = document.getElementById('nwBigSubRight');
  const btnRec = document.getElementById('nwBtnRecord');
  const rdy = !!st.step_ready;

  if (step < 5) {
    if (tEl) tEl.innerText = NW_TITLES[step];
    if (iEl) iEl.innerText = NW_INSTR[step];
    if (box) box.style.borderColor = rdy ? '#10b981' : '#0284c7';
    if (lCard) lCard.style.borderColor = rdy ? '#10b981' : '#06b6d4';

    if (step === 3) {
      if (lLbl) lLbl.innerText = 'DISTÂNCIA AO HOME';
      if (lVal) { lVal.innerText = (st.dist_m || 0).toFixed(1) + ' m'; lVal.style.color = rdy ? '#34d399' : '#facc15'; }
      if (lSub) lSub.innerText = 'Proa: ' + (st.fused_heading || 0).toFixed(0) + '° | Azimute GPS: ' + (st.walk_az_deg || 0).toFixed(0) + '°';
      if (rLbl) rLbl.innerText = 'SINAL GPS';
      if (rVal) { rVal.innerText = st.gps_fix ? ((st.sats || 0) + ' SAT') : 'NO FIX'; rVal.style.color = st.gps_fix ? '#34d399' : '#ef4444'; }
      if (rSub) rSub.innerText = 'Pontos gravados: ' + (st.track_points || 0);
    } else if (step === 1 || step === 2) {
      if (lLbl) lLbl.innerText = 'RODOU (dYAW VS P1)';
      if (lVal) {
        const dy = st.delta_p1_deg || 0;
        lVal.innerText = (dy >= 0 ? '+' : '') + dy.toFixed(0) + '°';
        lVal.style.color = rdy ? '#34d399' : '#38bdf8';
      }
      if (lSub) lSub.innerText = 'Proa atual: ' + (st.fused_heading || 0).toFixed(1) + '°';
      if (rLbl) rLbl.innerText = 'ALVO ESPERADO';
      if (rVal) { rVal.innerText = step === 1 ? '+90° E' : '180° S'; rVal.style.color = '#facc15'; }
      if (rSub) rSub.innerText = 'Erro: ' + ((st.live_err_deg || 0) >= 0 ? '+' : '') + (st.live_err_deg || 0).toFixed(0) + '°';
    } else {
      if (lLbl) lLbl.innerText = 'PROA ATUAL';
      if (lVal) { lVal.innerText = (st.fused_heading || 0).toFixed(0) + '°'; lVal.style.color = rdy ? '#34d399' : '#38bdf8'; }
      if (lSub) lSub.innerText = 'Raw: ' + (st.raw_heading || 0).toFixed(1) + '° | Off: ' + ((st.offset || 0) >= 0 ? '+' : '') + (st.offset || 0).toFixed(1) + '°';
      if (rLbl) rLbl.innerText = step === 0 ? 'ALVO NORTE' : 'RUMO AO HOME';
      if (rVal) { rVal.innerText = step === 0 ? '0° N' : ((st.target_deg || 0).toFixed(0) + '°'); rVal.style.color = '#facc15'; }
      if (rSub) rSub.innerText = step === 0 ? ('GPS: ' + (st.gps_fix ? 'FIX 3D' : 'SEM FIX') + ' (' + (st.sats || 0) + ' sats)') : ('Dist: ' + (st.dist_m || 0).toFixed(1) + 'm | Sim Leme: ' + ((st.sim_rudder_pct || 0) >= 0 ? '+' : '') + (st.sim_rudder_pct || 0) + '%');
    }
    if (btnRec) {
      btnRec.disabled = false;
      btnRec.style.background = rdy ? '#10b981' : '#0284c7';
      btnRec.style.color = rdy ? '#020617' : '#fff';
      btnRec.innerHTML = '<i class="fa-solid fa-circle-check"></i> ' + (step < 4 ? ((rdy ? 'OK! ' : '') + 'GRAVAR PASSO ' + (step + 1) + '/5') : ((rdy ? 'OK! ' : '') + 'CONCLUIR & GUARDAR NO SD'));
    }
  } else {
    if (tEl) tEl.innerText = st.overall_pass ? '✓ TESTE CONCLUÍDO: TUDO OK!' : '⚠ TESTE CONCLUÍDO: VERIFICAR DIAGNÓSTICO';
    if (iEl) iEl.innerText = (st.diag_line1 || '') + ' — ' + (st.diag_line2 || '');
    if (box) box.style.borderColor = st.overall_pass ? '#10b981' : '#f97316';
    if (lLbl) lLbl.innerText = 'RESULTADO RTL';
    if (lVal) { lVal.innerText = st.overall_pass ? 'OK' : 'REVER'; lVal.style.color = st.overall_pass ? '#34d399' : '#fb923c'; }
    if (lSub) lSub.innerText = st.sd_saved ? 'Guardado em /nav_test_wizard.txt' : 'Relatório em memória';
    if (rLbl) rLbl.innerText = 'OFFSET SUGERIDO';
    if (rVal) { const ro = st.recommended_offset || 0; rVal.innerText = (ro >= 0 ? '+' : '') + ro.toFixed(0) + '°'; rVal.style.color = '#facc15'; }
    if (rSub) rSub.innerText = 'Offset atual: ' + ((st.offset || 0) >= 0 ? '+' : '') + (st.offset || 0).toFixed(1) + '°';
    if (btnRec) {
      btnRec.style.background = '#334155';
      btnRec.style.color = '#f8fafc';
      btnRec.innerHTML = '<i class="fa-solid fa-rotate"></i> TESTE CONCLUÍDO (CLIQUE P/ NOVO TESTE)';
    }
    if (nwLastLoadedRun !== st.run_id) {
      nwLastLoadedRun = st.run_id;
      nwLoadReportText();
    }
  }
  const db = document.getElementById('nwDiagBanner');
  if (db) {
    if (step >= 5 && st.diag_line1) {
      db.style.display = 'block';
      db.style.background = st.overall_pass ? '#064e3b' : '#7c2d12';
      db.style.color = st.overall_pass ? '#a7f3d0' : '#fed7aa';
      db.style.border = '1px solid ' + (st.overall_pass ? '#10b981' : '#f97316');
      db.innerText = st.diag_line1 + ' | ' + (st.diag_line2 || '');
    } else {
      db.style.display = 'none';
    }
  }
}

function pollNavWizardState() {
  fetch('/api/nav_wizard/state').then(r => r.json()).then(renderNavWizardUI).catch(() => {});
}
function nwRecordStep() {
  fetch('/api/nav_wizard/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action: 'record' })
  }).then(r => r.json()).then(st => {
    renderNavWizardUI(st);
    if (st.step >= 5) {
      nwLoadReportText();
      showStatus('Teste de Navegação concluído e gravado no cartão SD!');
    } else {
      showStatus('Passo ' + st.step + '/5 gravado!');
    }
  }).catch(e => showStatus('Erro no Wizard: ' + e, true));
}
function nwResetWizard() {
  fetch('/api/nav_wizard/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action: 'reset' })
  }).then(r => r.json()).then(st => {
    nwLastLoadedRun = 0;
    renderNavWizardUI(st);
    showStatus('Wizard reiniciado no Passo 1/5!');
  }).catch(() => {});
}
function nwToggleMotorInvert() {
  fetch('/api/nav_wizard/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action: 'motor_invert' })
  }).then(r => r.json()).then(st => {
    renderNavWizardUI(st);
    showStatus('Sentido do Motor ESC: ' + (st.motor_inverted ? 'INVERTIDO (REVERSO)' : 'NORMAL (PADRÃO)'));
  }).catch(() => {});
}
function nwTestMotorForward() {
  fetch('/api/nav_wizard/action', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ action: 'motor_test' })
  }).then(r => r.json()).then(st => {
    renderNavWizardUI(st);
    showStatus('Pulso de teste +25% (Frente) enviado durante 1 segundo!');
  }).catch(() => {});
}
function nwLoadReportText() {
  fetch('/api/nav_wizard').then(r => r.text()).then(t => {
    const p = document.getElementById('nwReportPre');
    if (p) p.innerText = t;
  }).catch(() => {});
}
function nwCopyReport() {
  const p = document.getElementById('nwReportPre');
  if (!p) return;
  navigator.clipboard.writeText(p.innerText).then(() => showStatus('Relatório copiado para a área de transferência!')).catch(() => alert('Copie manualmente o texto da caixa.'));
}
document.addEventListener('DOMContentLoaded', () => {
  pollNavWizardState();
  setInterval(pollNavWizardState, 650);
  setTimeout(nwLoadReportText, 400);
});
</script>
"""


def main():
    ROVER_DIR = WWW_DIR / "rover"
    BASE_DIR = WWW_DIR / "base"
    ROVER_DIR.mkdir(parents=True, exist_ok=True)
    BASE_DIR.mkdir(parents=True, exist_ok=True)

    print(f"[*] A gerar ficheiros web em:")
    print(f"    - Raiz partilhada: {WWW_DIR}")
    print(f"    - Subpasta Rover:  {ROVER_DIR}")
    print(f"    - Subpasta Base:   {BASE_DIR}")

    # 1. style.css & app.js na raiz
    with open(WWW_DIR / "style.css", "w", encoding="utf-8") as f:
        f.write(STYLE_CSS.strip() + "\n")
    print(f"  [+] {WWW_DIR / 'style.css'} ({len(STYLE_CSS)} bytes)")

    with open(WWW_DIR / "app.js", "w", encoding="utf-8") as f:
        f.write(APP_JS.replace("v2.1.0", ROVER_VER_STR).strip() + "\n")
    print(f"  [+] {WWW_DIR / 'app.js'} ({len(APP_JS)} bytes)")

    # Extrair blocos modulares de CONFIG_CONTENT para subpáginas leves no MicroSD
    cfg_src = CONFIG_CONTENT.replace("v2.1.0", ROVER_VER_STR)
    js_head_geral = _extract_between(cfg_src, "<script>", "function updateRackBadge(inv)")
    js_act_part = _extract_between(cfg_src, "function updateRackBadge(inv)", "let ledBrightTimer = null;")
    js_leds_part = _extract_between(cfg_src, "let ledBrightTimer = null;", "// ----------------- Depuração e Calibração Bússola GY-BNO055 -----------------")
    js_cmp_part = _extract_between(cfg_src, "// ----------------- Depuração e Calibração Bússola GY-BNO055 -----------------", "function loadConfig()")
    js_load_save = _extract_between(cfg_src, "function loadConfig()", "// ----------------- Funções OTA Dual ESP32-C6 -----------------")
    js_ota_part = _extract_between(cfg_src, "// ----------------- Funções OTA Dual ESP32-C6 -----------------", "// ----------------- Painéis Colapsáveis (Configurações do Rover) -----------------")
    js_dom_ready = "\ndocument.addEventListener('DOMContentLoaded', () => { if (typeof loadConfig === 'function') loadConfig(); });\n</script>"

    js_geral = js_head_geral + "\n" + js_load_save + js_dom_ready
    js_atuadores = js_head_geral + "\n" + js_act_part + "\n" + js_load_save + js_dom_ready
    js_leds = js_head_geral + "\n" + js_leds_part + "\n" + js_load_save + js_dom_ready
    js_bussola = js_head_geral + "\n" + js_cmp_part + "\n</script>"
    js_ota = js_head_geral + "\n" + js_load_save + "\n" + js_ota_part + js_dom_ready

    card_geral = _extract_between(cfg_src, '<form id="configForm"', '  <div class="card" style="border:1px solid #f59e0b;">')
    card_save = _extract_between(cfg_src, '  <div class="card" style="border-color:var(--primary);">\n    <div class="card-title">\n      <span><i class="fa-solid fa-floppy-disk"></i> Gravar e Sincronizar Tudo</span>', '<!-- Secção OTA (Dual ESP32-C6) -->')
    card_atuadores = _extract_between(cfg_src, '  <div class="card" style="border:1px solid #f59e0b;">', '  <div class="card" style="border:1px solid #a855f7;">')
    card_leds = _extract_between(cfg_src, '  <div class="card" style="border:1px solid #a855f7;">', '  <div class="card" style="border:1px solid #06b6d4;" id="compassDebugCard">')
    card_bussola = _extract_between(cfg_src, '  <div class="card" style="border:1px solid #06b6d4;" id="compassDebugCard">', '  <div class="card" style="border-color:var(--primary);">\n    <div class="card-title">\n      <span><i class="fa-solid fa-floppy-disk"></i> Gravar e Sincronizar Tudo</span>')
    card_ota = _extract_between(cfg_src, '<!-- Secção OTA (Dual ESP32-C6) -->', '<script>')

    motor_esc_card = """
  <div class="card" style="border:1px solid #eab308;">
    <div class="card-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
      <span><i class="fa-solid fa-propeller" style="color:#facc15;"></i> Sentido de Propulsão do Motor ESC (Manual &amp; RTL)</span>
      <span id="actMotorPwmBadge" class="badge" style="background:#090d16;color:#38bdf8;border:1px solid #1e293b;font-family:monospace;">+100% -> 2000 us</span>
    </div>
    <p style="color:var(--muted);font-size:0.875rem;margin-bottom:14px;">
      Se a hélice empurrar o barco para trás quando comanda potência positiva (ou quando ativa o RTL), inverta aqui o sentido lógico do sinal PWM enviado ao ESC.
    </p>
    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:12px;background:rgba(15,23,42,0.6);border:1px solid #334155;border-radius:10px;padding:12px 14px;">
      <div>
        <div class="stat-label">Sentido Atual do Motor ESC:</div>
        <div id="actMotorDirTxt" style="font-size:1.3rem;font-weight:800;color:#34d399;margin-top:4px;">NORMAL (PADRÃO)</div>
      </div>
      <div class="btn-group">
        <button type="button" onclick="actToggleMotorInv()" class="btn btn-secondary" style="background:#1e293b;border:1px solid #f59e0b;color:#fde68a;font-weight:700;">
          <i class="fa-solid fa-arrows-rotate"></i> Alternar Sentido (Normal / Invertido)
        </button>
        <button type="button" onclick="actTestMotorFwd()" class="btn btn-primary" style="background:#059669;color:#fff;font-weight:700;">
          <i class="fa-solid fa-play"></i> Testar Frente (+25% por 1 seg)
        </button>
      </div>
    </div>
  </div>
  <script>
  function refreshActMotorUI(inv) {
    const t = document.getElementById('actMotorDirTxt');
    if (t) { t.innerText = inv ? 'INVERTIDO (REVERSO)' : 'NORMAL (PADRÃO)'; t.style.color = inv ? '#fb923c' : '#34d399'; }
    const b = document.getElementById('actMotorPwmBadge');
    if (b) b.innerText = inv ? '+100% -> 1000 us' : '+100% -> 2000 us';
  }
  function actToggleMotorInv() {
    fetch('/api/nav_wizard/action', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({action:'motor_invert'}) })
      .then(r => r.json()).then(st => { refreshActMotorUI(!!st.motor_inverted); showStatus('Sentido do Motor ESC alterado!'); }).catch(() => {});
  }
  function actTestMotorFwd() {
    fetch('/api/nav_wizard/action', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({action:'motor_test'}) })
      .then(r => r.json()).then(() => showStatus('Pulso de teste +25% (1s) enviado ao motor!')).catch(() => {});
  }
  document.addEventListener('DOMContentLoaded', () => {
    fetch('/api/rover/config').then(r => r.json()).then(d => refreshActMotorUI(!!d.motor_inverted)).catch(() => {});
  });
  </script>
"""

    # 2. Páginas do Rover (Menu Hub + 7 Subpáginas leves no MicroSD)
    gps_rover = generate_html_page("Telemetria GPS", "gps", GPS_CONTENT.replace("v2.1.0", ROVER_VER_STR))
    bat_rover = generate_html_page("Monitor da Bateria LiPo 4S", "battery", BATTERY_CONTENT)
    ctrl_rover = generate_html_page("Comandar Boia", "control", CONTROL_CONTENT)
    cfg_menu_rover = generate_html_page("Menu de Configurações", "config", ROVER_CFG_MENU_CONTENT.replace("v2.1.0", ROVER_VER_STR))
    cfg_nav_wiz_rover = generate_html_page("Wizard Teste de Navegação & RTL", "config", ROVER_CFG_NAV_WIZARD_CONTENT)
    cfg_bussola_rover = generate_html_page("Bússola GY-BNO055 & Norte", "config", CFG_BACK_BAR + card_bussola + "\n" + js_bussola)
    cfg_atuadores_rover = generate_html_page("Motor ESC, Cremalheira & Âncora", "config", CFG_BACK_BAR + motor_esc_card + "\n<form id=\"configForm\" onsubmit=\"saveAllConfig(event)\">\n" + card_atuadores + "\n" + card_save + "\n" + js_atuadores)
    cfg_geral_rover = generate_html_page("Identidade, Ecrã LCD & AP", "config", CFG_BACK_BAR + card_geral + "\n" + card_save + "\n" + js_geral)
    cfg_leds_rover = generate_html_page("Iluminação Náutica WS2812B & LED C6", "config", CFG_BACK_BAR + "<form id=\"configForm\" onsubmit=\"saveAllConfig(event)\">\n" + card_leds + "\n" + card_save + "\n" + js_leds)
    cfg_lora_con_rover = generate_html_page("Rádio LoRa 433MHz & Consola", "config", CFG_BACK_BAR + ROVER_LORA_CARD + "\n" + ROVER_CONSOLE_CARD)
    cfg_ota_rover = generate_html_page("Atualização de Firmware OTA", "config", CFG_BACK_BAR + card_ota + "\n" + js_ota)
    wifi_rover = generate_html_page("Configuração WiFi", "wifi", WIFI_CONTENT)
    sd_rover = generate_html_page("Explorador do Cartão MicroSD", "sd", SD_CONTENT)

    rover_files = [
        ("index.html", gps_rover),
        ("gps.html", gps_rover),
        ("battery.html", bat_rover),
        ("control.html", ctrl_rover),
        ("config.html", cfg_menu_rover),
        ("cfg_nav_wizard.html", cfg_nav_wiz_rover),
        ("cfg_bussola.html", cfg_bussola_rover),
        ("cfg_atuadores.html", cfg_atuadores_rover),
        ("cfg_geral.html", cfg_geral_rover),
        ("cfg_leds.html", cfg_leds_rover),
        ("cfg_lora_console.html", cfg_lora_con_rover),
        ("cfg_ota.html", cfg_ota_rover),
        ("wifi.html", wifi_rover),
        ("sd.html", sd_rover)
    ]

    for fname, content in rover_files:
        # Salva em /www/rover/
        with open(ROVER_DIR / fname, "w", encoding="utf-8") as f:
            f.write(content.strip() + "\n")
        # Mantém cópia de compatibilidade em /www/
        with open(WWW_DIR / fname, "w", encoding="utf-8") as f:
            f.write(content.strip() + "\n")
    print(f"  [+] {len(rover_files)} páginas geradas em {ROVER_DIR} e espelhadas em {WWW_DIR}")

    # 3. Páginas especializadas da Base Station
    extra_head_mission = """
  <link rel="stylesheet" href="/leaflet/leaflet.css" onerror="this.onerror=null;this.href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css';">
  <script src="/leaflet/leaflet.js"></script>
  <script>
    if (typeof L === 'undefined') {
      document.write('<link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css">');
      document.write('<script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"><\\/script>');
    }
  </script>
"""
    mission_base = generate_base_html_page("Missão & Frota", "mission", BASE_MISSION_CONTENT.replace("v2.1.0", BASE_VER_STR), extra_head=extra_head_mission)
    portal_base = generate_base_html_page("Estado da Ligação ao Portal", "portal", BASE_PORTAL_CONTENT.replace("v2.1.0", BASE_VER_STR))
    config_base = generate_base_html_page("Configuração da Base Station", "config", BASE_CONFIG_CONTENT.replace("v2.1.0", BASE_VER_STR))
    wifi_base = generate_base_html_page("Configuração WiFi da Base", "wifi", BASE_WIFI_CONTENT.replace("v2.1.0", BASE_VER_STR))
    sd_base = generate_base_html_page("Explorador MicroSD da Base", "sd", BASE_SD_CONTENT.replace("v2.1.0", BASE_VER_STR))

    redirect_gps = """<!DOCTYPE html><html lang="pt"><head><meta charset="UTF-8"><meta http-equiv="refresh" content="0; url=/mission#map"><script>location.replace('/mission#map');</script></head><body style="background:#0b1329;color:#fff;font-family:sans-serif;text-align:center;padding:50px;">A redirecionar para Missão (Mapa)...</body></html>"""
    redirect_bat = """<!DOCTYPE html><html lang="pt"><head><meta charset="UTF-8"><meta http-equiv="refresh" content="0; url=/mission#battery"><script>location.replace('/mission#battery');</script></head><body style="background:#0b1329;color:#fff;font-family:sans-serif;text-align:center;padding:50px;">A redirecionar para Missão (Bateria)...</body></html>"""
    redirect_ctrl = """<!DOCTYPE html><html lang="pt"><head><meta charset="UTF-8"><meta http-equiv="refresh" content="0; url=/mission#control"><script>location.replace('/mission#control');</script></head><body style="background:#0b1329;color:#fff;font-family:sans-serif;text-align:center;padding:50px;">A redirecionar para Missão (Comandos)...</body></html>"""

    base_files = [
        ("index.html", mission_base),
        ("mission.html", mission_base),
        ("portal.html", portal_base),
        ("config.html", config_base),
        ("wifi.html", wifi_base),
        ("gps.html", redirect_gps),
        ("battery.html", redirect_bat),
        ("control.html", redirect_ctrl),
        ("sd.html", sd_base)
    ]

    for fname, content in base_files:
        with open(BASE_DIR / fname, "w", encoding="utf-8") as f:
            f.write(content.strip() + "\n")
        # Mantém cópia de compatibilidade em /www/ se for mission.html
        if fname == "mission.html":
            with open(WWW_DIR / fname, "w", encoding="utf-8") as f:
                f.write(content.strip() + "\n")
    print(f"  [+] 9 páginas especializadas geradas em {BASE_DIR}")

    print("\n[OK] Todas as páginas web do Rover e da Base Station foram geradas com sucesso!")

if __name__ == "__main__":
    main()

