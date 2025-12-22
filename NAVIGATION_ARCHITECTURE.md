# MedConnect Navigation Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                          APP HEADER                              │
│  [Logo] Suham.AI    [Menu ▼] [User Profile ▼]                  │
│                                                                  │
│  Menu Items:           User Profile:                            │
│  • Dashboard           • Dr. [phone]                            │
│  • New Patient         • Role: doctor                           │
│  • New Consultation    • ────────────                           │
│  • My Patients         • Logout                                 │
└─────────────────────────────────────────────────────────────────┘
┌─────────────────────────────────────────────────────────────────┐
│                       BREADCRUMBS BAR                            │
│  🏠 Dashboard > 👥 My Patients > 📋 Consultation #123          │
│  [Clickable]    [Clickable]       [Current - Not clickable]    │
└─────────────────────────────────────────────────────────────────┘
┌─────────────────────────────────────────────────────────────────┐
│                                                                  │
│                       PAGE CONTENT                               │
│                                                                  │
│              (Scrollable content area)                           │
│                                                                  │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
┌─────────────────────────────────────────────────────────────────┐
│                          APP FOOTER                              │
│                                                                  │
│  Quick Links:                                                    │
│  Dashboard | Patients | New Patient | New Consultation          │
│                                                                  │
│  © 2025 Suham.AI - Digital Health Platform                      │
│  Version 1.0.0                                                   │
└─────────────────────────────────────────────────────────────────┘
```

## Navigation Flow Diagram

```
                           LOGIN SCREEN
                                 │
                                 │ (Login)
                                 ▼
                           DASHBOARD ──────────────────┐
                         (🏠 Dashboard)                │
                                 │                     │
                    ┌────────────┼────────────┐       │
                    │            │            │       │
                    ▼            ▼            ▼       │
              NEW PATIENT   MY PATIENTS   SELECT     │
           (🏠>👤 New)    (🏠>👥 List)   PATIENT    │
                                │       (🏠>🔍)      │
                                │            │        │
                                │            ▼        │
                                │        CAPTURE      │
                                │     CONSULTATION    │
                                │   (🏠>🔍>📷)       │
                                │            │        │
                                │            │        │
                                └────────────┴────────┘
                                            │
                                            ▼
                                   CONSULTATION
                                      DETAILS
                                 (🏠>👥>📋 #123)
```

## Component Hierarchy

```
AppLayout
  ├── AppHeader (if showHeader=true)
  │   ├── Logo & Title
  │   ├── Navigation Menu (PopupMenu)
  │   │   ├── Dashboard
  │   │   ├── New Patient
  │   │   ├── New Consultation
  │   │   └── My Patients
  │   └── User Profile Menu (PopupMenu)
  │       ├── User Info (Name, Role)
  │       └── Logout
  │
  ├── Breadcrumbs (if showBreadcrumbs=true && items.isNotEmpty)
  │   └── List of BreadcrumbItems
  │       ├── [Icon] Label (clickable if route provided)
  │       ├── Chevron separator
  │       └── ... (repeated)
  │
  ├── Child Content (Expanded - takes remaining space)
  │   └── Your page content here
  │
  └── AppFooter (if showFooter=true)
      ├── Quick Links (Wrap)
      │   ├── Dashboard
      │   ├── Patients
      │   ├── New Patient
      │   └── New Consultation
      └── Copyright & Version Info
```

## Navigation Methods Comparison

### Before Implementation:
```
User at: Consultation Details
↓
[Back Button] → Select Patient
↓
[Back Button] → Dashboard
```

### After Implementation:
```
User at: Consultation Details
Breadcrumbs: Dashboard > Patients > Consultation #123

Option 1: Click "Patients" in breadcrumb → Go to Patients List
Option 2: Click "Dashboard" in breadcrumb → Go to Dashboard
Option 3: Use Header Menu → Select any main section
Option 4: Use Footer Links → Quick navigate
Option 5: Use Back Button → Previous page (still works)
```

## State Flow

```
┌─────────────┐
│  AuthState  │ ◄──────────────┐
└──────┬──────┘                │
       │                       │
       │ (provides)            │ (updates)
       ▼                       │
┌─────────────┐         ┌──────┴──────┐
│ AppHeader   │         │   Logout    │
│  (displays  │────────►│   Action    │
│  user info) │         └─────────────┘
└─────────────┘
```

## Widget Communication

```
GoRouter (Navigation)
    ↓
    ├── context.go('/path')  ← Used by all widgets
    │
AppLayout (Layout Structure)
    ↓
    ├── AppHeader (reads AuthState)
    ├── Breadcrumbs (receives BreadcrumbItem[])
    └── AppFooter (uses GoRouter)
```

## Typical User Journey

```
1. Login Screen (No AppLayout)
   │
   ├─► Enter credentials
   └─► Success
       │
2. Dashboard (AppLayout with root breadcrumb)
   │
   ├─► Click "New Patient" from:
   │   • Dashboard card
   │   • Header menu
   │   • Footer link
   │
3. Create Patient Screen
   │   Breadcrumbs: Dashboard > New Patient
   │
   ├─► Fill form & Submit
   │
4. Redirected to Dashboard
   │
   ├─► Click "New Consultation"
   │
5. Select Patient Screen
   │   Breadcrumbs: Dashboard > Select Patient
   │
   ├─► Choose patient
   │
6. Capture Consultation Screen
   │   Breadcrumbs: Dashboard > Select Patient > Capture
   │
   ├─► Take photo & Upload
   │
7. Consultation Details Screen
   │   Breadcrumbs: Dashboard > Patients > Consultation #123
   │
   ├─► Can navigate back via:
   │   • Click "Dashboard" in breadcrumb
   │   • Click "Patients" in breadcrumb
   │   • Use header menu
   │   • Use footer links
   └─► Any of above options
```
