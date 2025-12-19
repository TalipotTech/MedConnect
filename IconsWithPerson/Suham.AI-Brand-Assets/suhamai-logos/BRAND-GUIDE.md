# Suham.AI Brand Guide

## 🏥 About Suham.AI

**Suham.AI** - AI-Powered Healthcare Platform

### Name Meaning
**सुहम (Suham)** - Sanskrit/Hindi word meaning:
- "I'm cured"
- "I'm well"
- "I'm OK"
- "Healed"

### Tagline Options
- **Primary:** "I'm Cured. I'm OK."
- **Secondary:** "AI-Powered Healthcare"
- **Hindi:** "मैं ठीक हूं" (Main Theek Hoon)

---

## 🎨 Brand Colors

### Primary Palette

| Color | Name | Hex | RGB | Usage |
|-------|------|-----|-----|-------|
| 🔵 | **Medical Blue** | `#0EA5E9` | rgb(14, 165, 233) | Primary brand color |
| 🟣 | **AI Purple** | `#8B5CF6` | rgb(139, 92, 246) | Secondary, gradients |
| 🟢 | **Health Teal** | `#14B8A6` | rgb(20, 184, 166) | AI accents, success |
| 🩵 | **Cyan Accent** | `#22D3EE` | rgb(34, 211, 238) | AI pulse, highlights |

### Neutral Palette

| Color | Hex | Usage |
|-------|-----|-------|
| **Text Primary** | `#0F172A` | Main text |
| **Text Secondary** | `#64748B` | Subtitles, captions |
| **Text Muted** | `#94A3B8` | Hints, placeholders |
| **Background** | `#F8FAFC` | Page background |
| **White** | `#FFFFFF` | Cards, icon elements |

### Gradients

```css
/* Primary Gradient (Blue to Purple) */
background: linear-gradient(135deg, #0EA5E9 0%, #8B5CF6 100%);

/* AI Accent Gradient (Teal to Cyan) */
background: linear-gradient(90deg, #14B8A6 0%, #22D3EE 100%);

/* Text Gradient */
background: linear-gradient(90deg, #0EA5E9 0%, #8B5CF6 60%, #14B8A6 100%);
```

---

## 📐 Logo Dimensions

### iOS App Icons

| Context | Size (px) | File Name |
|---------|-----------|-----------|
| App Store | 1024×1024 | `ios-appstore-1024.png` |
| iPhone @3x | 180×180 | `ios-iphone-180.png` |
| iPhone @2x | 120×120 | `ios-iphone-120.png` |
| iPad Pro @2x | 167×167 | `ios-ipad-167.png` |
| iPad @2x | 152×152 | `ios-ipad-152.png` |
| Spotlight @3x | 120×120 | `ios-spotlight-120.png` |
| Spotlight @2x | 80×80 | `ios-spotlight-80.png` |
| Settings @3x | 87×87 | `ios-settings-87.png` |
| Settings @2x | 58×58 | `ios-settings-58.png` |
| Notification @3x | 60×60 | `ios-notification-60.png` |
| Notification @2x | 40×40 | `ios-notification-40.png` |

### Android App Icons

| Density | Size (px) | File Name |
|---------|-----------|-----------|
| Play Store | 512×512 | `android-playstore-512.png` |
| xxxhdpi | 192×192 | `android-xxxhdpi-192.png` |
| xxhdpi | 144×144 | `android-xxhdpi-144.png` |
| xhdpi | 96×96 | `android-xhdpi-96.png` |
| hdpi | 72×72 | `android-hdpi-72.png` |
| mdpi | 48×48 | `android-mdpi-48.png` |
| ldpi | 36×36 | `android-ldpi-36.png` |

### Web & PWA Icons

| Context | Size (px) | File Name |
|---------|-----------|-----------|
| PWA Large | 512×512 | `pwa-512.png` |
| PWA Medium | 192×192 | `pwa-192.png` |
| Apple Touch | 180×180 | `pwa-180.png` |
| PWA Small | 144×144 | `pwa-144.png` |
| Favicon XL | 96×96 | `pwa-96.png` |
| Favicon L | 72×72 | `pwa-72.png` |
| Favicon M | 48×48 | `pwa-48.png` |
| Favicon | 32×32 | `favicon-32.png` |
| Favicon Small | 16×16 | `favicon-16.png` |

### Social Media

| Platform | Size (px) | File Name |
|----------|-----------|-----------|
| Open Graph | 1200×1200 | `social-og-1200.png` |
| Profile | 400×400 | `social-profile-400.png` |

---

## 📁 File Structure

```
suhamai-logos/
├── SVG (Vector - Scalable)
│   ├── suhamai-icon.svg              # Primary app icon
│   ├── suhamai-icon-light.svg        # For dark backgrounds
│   ├── suhamai-icon-mono.svg         # Single color version
│   ├── suhamai-logo-horizontal.svg   # Icon + Name + Tagline
│   ├── suhamai-logo-stacked.svg      # Vertical layout
│   └── suhamai-text-only.svg         # Text only
│
└── png/
    ├── iOS/
    │   ├── ios-appstore-1024.png
    │   ├── ios-iphone-180.png
    │   └── ...
    ├── Android/
    │   ├── android-playstore-512.png
    │   └── ...
    ├── Web/
    │   ├── favicon-32.png
    │   ├── pwa-512.png
    │   └── ...
    └── Logos/
        ├── logo-horizontal-*.png
        ├── logo-stacked-*.png
        └── text-only-*.png
```

---

## 🖼️ Logo Variations

### 1. Primary Icon
- Blue-to-purple gradient background
- White medical cross
- Teal AI pulse line crossing through
- **Use for:** App icons, favicons, profile pictures

### 2. Light Version
- White background
- Colored cross and pulse
- **Use for:** Dark backgrounds, headers on dark mode

### 3. Monochrome
- Single blue color
- White elements
- **Use for:** Print, watermarks, loading states

### 4. Horizontal Logo
- Icon + "Suham.AI" + Tagline
- Aspect ratio: 4:1
- **Use for:** Headers, navigation bars, email signatures

### 5. Stacked Logo
- Icon above text
- Aspect ratio: ~1:1.2
- **Use for:** Splash screens, marketing materials, app stores

### 6. Text Only
- Just "Suham.AI" wordmark
- **Use for:** When icon is shown separately, footer text

---

## ✍️ Typography

### Logo Font
**Segoe UI Bold** or **Arial Bold**
- "Suham" - Bold 700
- "." - Regular, slightly smaller
- "AI" - Extra Bold 800

### App UI Font
**Inter** (Google Fonts)
```css
@import url('https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&display=swap');

font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif;
```

---

## 📱 App Icon Specifications

### iOS (Info.plist)
```xml
<key>CFBundleIcons</key>
<dict>
    <key>CFBundlePrimaryIcon</key>
    <dict>
        <key>CFBundleIconFiles</key>
        <array>
            <string>AppIcon</string>
        </array>
    </dict>
</dict>
```

### Android Adaptive Icon
```xml
<!-- res/mipmap-anydpi-v26/ic_launcher.xml -->
<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">
    <background android:drawable="@color/ic_launcher_background"/>
    <foreground android:drawable="@mipmap/ic_launcher_foreground"/>
</adaptive-icon>

<!-- colors.xml -->
<color name="ic_launcher_background">#0EA5E9</color>
```

### PWA Manifest
```json
{
  "name": "Suham.AI",
  "short_name": "Suham.AI",
  "description": "I'm Cured. I'm OK. - AI-Powered Healthcare",
  "icons": [
    {
      "src": "/icons/pwa-192.png",
      "sizes": "192x192",
      "type": "image/png",
      "purpose": "any maskable"
    },
    {
      "src": "/icons/pwa-512.png",
      "sizes": "512x512",
      "type": "image/png",
      "purpose": "any maskable"
    }
  ],
  "theme_color": "#0EA5E9",
  "background_color": "#FFFFFF"
}
```

---

## ✅ Logo Usage Guidelines

### DO ✓
- Use the primary gradient logo on light backgrounds
- Use the light/inverted logo on dark backgrounds
- Maintain minimum clear space (equal to icon height ÷ 4)
- Scale proportionally
- Use SVG for web when possible
- Keep the dot (.) between "Suham" and "AI"

### DON'T ✗
- Don't stretch or distort the logo
- Don't rotate the logo
- Don't change the brand colors
- Don't remove the dot from "Suham.AI"
- Don't add effects (shadows, glows) unless provided
- Don't place on busy backgrounds
- Don't use low-resolution versions for print

---

## 🎯 Brand Voice

### Tone
- **Caring** - We genuinely care about health outcomes
- **Trustworthy** - Medical-grade reliability
- **Intelligent** - AI-powered precision
- **Accessible** - Healthcare for everyone
- **Hopeful** - "I'm Cured" represents positive outcomes

### Key Messages
1. AI-powered healthcare assistance
2. Accurate medical document scanning
3. Connecting doctors, patients, pharmacies, and labs
4. Making healthcare accessible and efficient

---

## 🔗 Quick Reference

| Asset | Primary Use | Format |
|-------|------------|--------|
| `suhamai-icon.svg` | App icon base | SVG |
| `ios-appstore-1024.png` | iOS App Store | 1024×1024 PNG |
| `android-playstore-512.png` | Google Play Store | 512×512 PNG |
| `favicon-32.png` | Browser tab | 32×32 PNG |
| `logo-horizontal-*.png` | Website header | Various PNG |
| `social-og-1200.png` | Social sharing | 1200×1200 PNG |

---

## 📧 Contact

For brand inquiries: brand@suham.ai

---

© 2025 Suham.AI - All rights reserved.

**सुहम.AI** - मैं ठीक हूं | I'm Cured. I'm OK.
