# Navigation System Quick Reference

## Import Statement
```dart
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';
```

## Basic Usage

### Simple Page
```dart
AppLayout(
  breadcrumbs: [
    BreadcrumbItem(label: 'Dashboard', route: '/dashboard', icon: Icons.dashboard),
    BreadcrumbItem(label: 'Current Page', icon: Icons.page),
  ],
  child: YourPageContent(),
)
```

## Breadcrumb Patterns

### Root Level (Dashboard, etc.)
```dart
breadcrumbs: [
  BreadcrumbItem(label: 'Dashboard', icon: Icons.dashboard),
]
```

### Two Levels
```dart
breadcrumbs: [
  BreadcrumbItem(label: 'Dashboard', route: '/dashboard', icon: Icons.dashboard),
  BreadcrumbItem(label: 'Patients', icon: Icons.people),
]
```

### Three Levels
```dart
breadcrumbs: [
  BreadcrumbItem(label: 'Dashboard', route: '/dashboard', icon: Icons.dashboard),
  BreadcrumbItem(label: 'Patients', route: '/patients', icon: Icons.people),
  BreadcrumbItem(label: 'Patient Details', icon: Icons.person),
]
```

### With Dynamic Data
```dart
breadcrumbs: [
  const BreadcrumbItem(label: 'Dashboard', route: '/dashboard', icon: Icons.dashboard),
  BreadcrumbItem(label: 'Patient #$patientId', icon: Icons.person),
]
```

## Menu Items

Current menu items in the header:
- Dashboard (`/dashboard`)
- New Patient (`/patient/create`)
- New Consultation (`/patient/select`)
- My Patients (`/patients`)

To add more menu items, edit [app_header.dart](medconnect_app/lib/presentation/widgets/app_header.dart#L30-L70)

## Layout Options

```dart
// Hide header (e.g., for login/splash screens)
AppLayout(showHeader: false, child: Content())

// Hide footer
AppLayout(showFooter: false, child: Content())

// Hide breadcrumbs
AppLayout(showBreadcrumbs: false, child: Content())

// Hide all chrome (full content area)
AppLayout(
  showHeader: false,
  showFooter: false,
  showBreadcrumbs: false,
  child: Content(),
)
```

## Common Routes

| Page | Route | Breadcrumb Example |
|------|-------|-------------------|
| Dashboard | `/dashboard` | Dashboard |
| Patient List | `/patients` | Dashboard > My Patients |
| Create Patient | `/patient/create` | Dashboard > New Patient |
| Select Patient | `/patient/select` | Dashboard > Select Patient |
| Capture Consultation | `/consultation/capture/:id` | Dashboard > Select Patient > Capture |
| Consultation Details | `/consultation/details/:id` | Dashboard > Patients > Consultation #ID |

## Icons Reference

Common icons used:
- `Icons.dashboard` - Dashboard
- `Icons.people` - Patients list
- `Icons.person` - Individual patient
- `Icons.person_add` - Create patient
- `Icons.person_search` - Select patient
- `Icons.camera_alt` - Capture/camera
- `Icons.medical_services` - Consultation/medical
- `Icons.history` - History

## Examples from Codebase

### Dashboard Screen
```dart
return AppLayout(
  breadcrumbs: const [
    BreadcrumbItem(label: 'Dashboard', icon: Icons.dashboard),
  ],
  child: SingleChildScrollView(...),
);
```

### Patient List Screen
```dart
return AppLayout(
  breadcrumbs: const [
    BreadcrumbItem(label: 'Dashboard', route: '/dashboard', icon: Icons.dashboard),
    BreadcrumbItem(label: 'My Patients', icon: Icons.people),
  ],
  child: Column(...),
);
```

### Consultation Capture
```dart
return AppLayout(
  breadcrumbs: [
    const BreadcrumbItem(label: 'Dashboard', route: '/dashboard', icon: Icons.dashboard),
    const BreadcrumbItem(label: 'Select Patient', route: '/patient/select', icon: Icons.person_search),
    BreadcrumbItem(label: 'Capture Consultation', icon: Icons.camera_alt),
  ],
  child: _buildCaptureView(),
);
```

## Tips

1. **Always include `const`** where possible for breadcrumb items (performance)
2. **Last breadcrumb has no route** - represents current page
3. **Use meaningful icons** - helps visual navigation
4. **Keep breadcrumbs hierarchical** - follow logical page structure
5. **Use proper spacing** - Dashboard > Section > Page
