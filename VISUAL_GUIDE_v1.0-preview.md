# Visual Guide - UI Updates v1.0-preview

## Splash Screen (New Initial Screen)

```
┌─────────────────────────────────────────────────────────────┐
│                                                              │
│                     GRADIENT BACKGROUND                      │
│                   (Blue → Purple Gradient)                   │
│                                                              │
│                                                              │
│                    ╔═══════════════╗                        │
│                    ║               ║                        │
│                    ║   [SUHAM.AI   ║                        │
│                    ║     LOGO      ║                        │
│                    ║   STACKED]    ║                        │
│                    ║               ║                        │
│                    ╚═══════════════╝                        │
│                                                              │
│                                                              │
│                        ⭕ Loading...                         │
│                                                              │
│                  AI-POWERED HEALTHCARE                       │
│                                                              │
│                      v1.0-preview                            │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

**Details:**
- Gradient: #3B9FE0 (top) to #8B7FE6 (bottom)
- Logo: 280x280px, centered
- Loading indicator: White circular
- Duration: 2 seconds
- Auto-navigates based on auth status

---

## Header (Updated)

### Before:
```
┌─────────────────────────────────────────────────────────────┐
│ [Logo] Suham.AI              [Menu ▼] [User Avatar ▼]      │
└─────────────────────────────────────────────────────────────┘
```

### After:
```
┌─────────────────────────────────────────────────────────────┐
│ [Logo] Suham.AI [v1.0-preview]    [Menu ▼] [User Avatar ▼] │
└─────────────────────────────────────────────────────────────┘
```

**Version Badge Details:**
```
┌──────────────┐
│ v1.0-preview │  ← Orange border
└──────────────┘     Orange/transparent background
                     11px font, medium weight
```

**User Menu (Logout Feature):**
```
Click User Avatar →

┌─────────────────────┐
│ Dr. [phone number]  │  ← Disabled (info only)
│ Role: doctor        │
├─────────────────────┤
│ 🚪 Logout          │  ← Active, clickable
└─────────────────────┘
```

---

## Footer (Updated)

### Before:
```
┌─────────────────────────────────────────────────────────────┐
│ Dashboard | Patients | New Patient | New Consultation       │
│ ─────────────────────────────────────────────────────────   │
│          © 2025 Suham.AI - Digital Health Platform          │
│                       Version 1.0.0                          │
└─────────────────────────────────────────────────────────────┘
```

### After:
```
┌─────────────────────────────────────────────────────────────┐
│ Dashboard | Patients | New Patient | New Consultation       │
│ ─────────────────────────────────────────────────────────   │
│    © 2025 Ensate Technologies Pvt Ltd. All rights reserved. │
│              Suham.AI - Digital Health Platform              │
└─────────────────────────────────────────────────────────────┘
```

**Changes:**
1. Copyright holder: **Ensate Technologies Pvt Ltd**
2. "All rights reserved" added
3. Product name moved to second line
4. Version removed from footer (now in header)

---

## Complete Screen Layout

```
╔═══════════════════════════════════════════════════════════════╗
║                          HEADER                                ║
║  [Logo] Suham.AI [v1.0-preview]  [Menu ▼] [User Avatar ▼]    ║
╠═══════════════════════════════════════════════════════════════╣
║                       BREADCRUMBS                              ║
║  🏠 Dashboard > 👥 My Patients > 📋 Current Page             ║
╠═══════════════════════════════════════════════════════════════╣
║                                                                ║
║                                                                ║
║                      PAGE CONTENT                              ║
║                   (Scrollable Area)                            ║
║                                                                ║
║                                                                ║
╠═══════════════════════════════════════════════════════════════╣
║                          FOOTER                                ║
║  Dashboard | Patients | New Patient | New Consultation        ║
║  ───────────────────────────────────────────────────────────  ║
║   © 2025 Ensate Technologies Pvt Ltd. All rights reserved.    ║
║             Suham.AI - Digital Health Platform                 ║
╚═══════════════════════════════════════════════════════════════╝
```

---

## Navigation Flow with Splash Screen

```
App Launch
    │
    ▼
┌─────────────┐
│   SPLASH    │ (2 seconds)
│   SCREEN    │
└──────┬──────┘
       │
       │ Check Auth Status
       │
       ├─────────────────┐
       │                 │
   Logged In         Not Logged In
       │                 │
       ▼                 ▼
  ┌─────────┐      ┌─────────┐
  │Dashboard│      │  Login  │
  └─────────┘      └─────────┘
```

---

## Logout Flow

```
User clicks Avatar
    │
    ▼
Popup Menu Opens
    │
    ▼
User clicks "Logout"
    │
    ▼
┌──────────────────────┐
│ Call API /logout     │
│ Clear Access Token   │
│ Clear Refresh Token  │
│ Reset Auth State     │
└──────────┬───────────┘
           │
           ▼
    Navigate to /login
           │
           ▼
    ┌──────────┐
    │  LOGIN   │
    │  SCREEN  │
    └──────────┘
```

---

## Color Palette

### Brand Colors (from logo)
```
Primary Blue:   #3B9FE0  ████
Primary Purple: #8B7FE6  ████
Cyan Accent:    #00BFA5  ████ (from hands in logo)
```

### UI Colors
```
Preview Badge:  Orange   ████
Header BG:      Default  ████
Footer BG:      Surface  ████
Text Primary:   #000000  ████
Text Secondary: #666666  ████
```

---

## Responsive Behavior

### Mobile (< 600px)
- Header: Compact, icons only for menu
- Version badge: Smaller text
- Footer: Stacked links
- Splash: Full screen

### Tablet (600-1200px)
- Header: Full width with all elements
- Version badge: Standard size
- Footer: Wrapped links
- Splash: Centered with max width

### Desktop (> 1200px)
- Header: Full width, generous spacing
- Version badge: Standard size
- Footer: Horizontal layout
- Splash: Centered with max width

---

## Typography

### Splash Screen
```
Logo: Image asset
Tagline: 14px, white, letter-spacing: 2
Version: 12px, white opacity 0.5
```

### Header
```
App Name: 20px, bold
Version Badge: 11px, medium weight, orange
Menu Items: 14px, standard
```

### Footer
```
Links: 12px, blue, underlined
Copyright: 12px, gray
Product Name: 10px, light gray
```

---

## Accessibility

### Touch Targets
- User avatar: 48x48 (minimum)
- Menu button: 48x48 (minimum)
- Footer links: 44px height minimum
- Logout button: Full menu width

### Contrast Ratios
- Header text on background: 4.5:1 minimum
- Footer text on background: 4.5:1 minimum
- Version badge: 3:1 minimum (colored UI element)

### Screen Reader
- User avatar: "User menu, Dr. [phone]"
- Logout button: "Logout"
- Version badge: "Version 1.0 preview"
- Splash logo: "Suham.AI logo"

---

## Animation Timing

```
Splash Screen:
  - Fade in: 300ms
  - Display: 2000ms
  - Navigate: Instant

Header Menu:
  - Open: 200ms
  - Close: 200ms

Footer Links:
  - Hover: 150ms
  - Press: 100ms

Logout:
  - Menu close: 200ms
  - Navigate: Instant
```

---

## Assets Checklist

✅ logo-stacked.png (280x280 or similar)
✅ logo.png (for header)
✅ All assets declared in pubspec.yaml
✅ Assets folder structure correct

---

## Browser/Platform Support

### Web
- Chrome ✅
- Firefox ✅
- Safari ✅
- Edge ✅

### Mobile
- Android 7.0+ ✅
- iOS 12.0+ ✅

### Features
- Touch/click ✅
- Keyboard navigation ✅
- Screen readers ✅
- Different screen sizes ✅
