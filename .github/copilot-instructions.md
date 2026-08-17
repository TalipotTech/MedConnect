# MedConnect (Suham.AI) - AI Coding Agent Instructions

## Project Overview

**MedConnect/Suham.AI** is an AI-powered medical practice management system with:
- **.NET 8.0 Backend** (`MedConnect.API/`) - REST API with JWT authentication
- **Flutter Mobile App** (`medconnect_app/`) - Cross-platform (iOS/Android/Web)
- **Hybrid Database**: SQL Server (relational) + MongoDB (flexible medical records)
- **AI Integration**: Google Vertex AI (Gemini) for OCR, Claude AI for medicine info/chatbot
- **GCP Deployment**: Cloud SQL, Cloud Storage, App Engine

## Architecture Essentials

### Backend: .NET Core API

**Database Strategy** - Dual storage with intelligent routing:
- **SQL Server** (via EF Core): Users, Patients, Prescriptions, Providers, Consultations (structured data)
- **MongoDB**: Prescription documents, medicine cache, chat sessions (semi-structured/nested data)
- Both use async patterns throughout - never block with `.Result` or `.Wait()`

**Repository Pattern** - Two implementations coexist:
1. **EF Core** (`Data/MedConnectDbContext.cs`) - For standard CRUD operations
2. **Dapper** (`Repositories/*.cs`) - For high-performance queries (Providers, OTP, Audit)
   - See `IProviderRepository`, `IOtpRepository`, `IPrescriptionRefRepository`
   - Always use parameterized queries to prevent SQL injection

**Service Layer Structure**:
```csharp
// Pattern: Interface + Implementation + DI registration
public interface IMyService { Task<Result> DoSomethingAsync(...); }
public class MyService : IMyService { ... }
// Register in Program.cs: builder.Services.AddScoped<IMyService, MyService>();
```

**AI Model Selection** - Intelligent cost optimization:
- `ModelSelectionService` analyzes image complexity (entropy, file size, compression)
- Routes to `gemini-2.5-flash` (cheap/fast) or `gemini-3-pro-preview` (accurate/slow)
- Configuration in `VertexAI` section of `appsettings.json`

**Key Controllers**:
- `AuthController` - JWT-based auth (register, login, refresh token)
- `ConsultationsController` - OCR processing of consultation notes
- `PrescriptionsController` - Prescription scanning and sharing
- `Doctor/DoctorPrescriptionController` - Doctor-specific prescription management
- `ProviderController` - Multi-role provider registration (pharmacy, lab, doctor)

**Authentication Flow**:
1. Client sends phone/password to `/api/auth/login`
2. Server validates, returns JWT token + refresh token
3. Client includes `Authorization: Bearer <token>` in subsequent requests
4. Token contains userId, phone, role claims

### Frontend: Flutter App

**State Management** - Riverpod-based reactive architecture:
- `Provider` for dependency injection (e.g., `authRepositoryProvider`)
- `StateNotifierProvider` for mutable state (e.g., `authStateProvider`)
- Example: `ref.read(authStateProvider.notifier).login(phone, password)`

**Navigation** - GoRouter with role-based routing:
- Routes defined in `config/router.dart`
- Auto-redirects based on user role: doctor → `/doctor-dashboard`, pharmacy → `/pharmacy-dashboard`
- Breadcrumb navigation via `AppLayout` wrapper with `BreadcrumbItem` list
- Use `context.go('/path')` for navigation, `context.pop()` for back

**API Communication**:
- Dio client in `core/network/api_client.dart`
- Base URL: Production (`kIsWeb && kReleaseMode`) → `https://api.suhamai.com/api`, Dev → `http://localhost:5000/api`
- Environment detection in `config/api_config.dart`

**Screen Structure**:
```dart
// Standard pattern for all screens
class MyScreen extends ConsumerStatefulWidget { ... }
class _MyScreenState extends ConsumerState<MyScreen> {
  // Always wrap in AppLayout for consistent UI
  @override Widget build(BuildContext context) {
    return AppLayout(
      showHeader: true,
      showBreadcrumbs: true,
      breadcrumbs: [BreadcrumbItem(icon: Icons.home, label: 'Dashboard', route: '/dashboard')],
      child: // Your content
    );
  }
}
```

**Role-Based Dashboards**:
- Doctor: Full patient management, consultations, prescriptions
- Pharmacy: View shared prescriptions, update status
- Lab: Lab result management
- Patient: View own records

## Developer Workflows

### Backend Development

**Running Locally**:
```powershell
# Terminal 1: Start Cloud SQL Proxy (required for local dev)
.\Start-SqlServerProxy.ps1  # Starts proxy on port 1433

# Terminal 2: Run API
cd MedConnect.API
dotnet run  # Swagger at http://localhost:5000/swagger
```

**Database Migrations**:
```powershell
cd MedConnect.API
dotnet ef migrations add <MigrationName>  # Create migration
dotnet ef database update                 # Apply to database
# Review migration files in Migrations/ before applying
```

**Adding New Endpoints**:
1. Create/update DTOs in `DTOs/`
2. Add service interface + implementation in `Services/`
3. Register service in `Program.cs`: `builder.Services.AddScoped<IMyService, MyService>()`
4. Create controller method in `Controllers/`, decorate with `[HttpGet/Post]` and `[Authorize]` if needed
5. Test with PowerShell scripts (pattern: `Test-*.ps1`)

**Configuration Management**:
- `appsettings.json` for defaults
- `appsettings.Development.json` for local overrides
- Environment variables for production (App Engine reads from app.yaml)
- Connection strings: `SqlServer`, `MongoDB` keys

### Flutter Development

**Running Locally**:
```powershell
# Start backend first (see above), then:
cd medconnect_app
flutter pub get                          # Install dependencies
flutter run -d chrome                    # Web dev
flutter run -d <device_id>              # Mobile device
```

**Code Generation** (for JSON serialization):
```powershell
flutter pub run build_runner build --delete-conflicting-outputs
```

**Adding New Screens**:
1. Create screen in `presentation/screens/`
2. Add route to `config/router.dart`
3. Create data model in `data/models/` if needed
4. Create repository in `data/repositories/` for API calls
5. Create provider in `core/providers/` for state management

**Testing Credentials** (seeded in database):
- Doctor: `9876543210` / `Doctor@123`
- Pharmacy: `9876543212` / `Pharmacy@123`

### Deployment

**Backend to GCP**:
```powershell
.\Deploy-MedConnect.ps1  # Deploys to App Engine (api.suhamai.com)
```

**Flutter Web**:
```powershell
.\Deploy-Flutter-Production.ps1  # Builds and deploys web app
```

**Android APK/AAB**:
```powershell
cd medconnect_app
flutter build appbundle --release  # For Play Store
flutter build apk --release        # For direct distribution
```

## Project-Specific Conventions

### Naming Patterns
- **C# Services**: `I<Name>Service` interface, `<Name>Service` implementation
- **C# Controllers**: Suffix with `Controller`, inherit from `ControllerBase`
- **C# DTOs**: Suffix with `Request`/`Response`/`Dto`, grouped in `DTOs/` folder
- **Flutter Screens**: Suffix with `Screen`, extend `ConsumerStatefulWidget` for state
- **Flutter Models**: Suffix with `Model`, use JSON serialization annotations

### Error Handling
- **Backend**: Return `IActionResult` types (`Ok()`, `BadRequest()`, `NotFound()`, `Unauthorized()`)
- **Backend**: Use try-catch with ILogger for exceptions, never expose internal errors to client
- **Flutter**: Use `try-catch` with `ScaffoldMessenger.of(context).showSnackBar()` for user feedback

### Logging
- **Backend**: Serilog with structured logging (`_logger.LogInformation("Event: {Event}", eventName)`)
- **Frontend**: Custom `AppLogger` service with log levels (info, warning, error)

### HIPAA Compliance
- All user actions logged to `AuditLogs` table (via `IAuditLogRepository`)
- Sensitive data (passwords) hashed with BCrypt
- PHI stored with encryption at rest (GCP Cloud SQL default)

## Integration Points

**Vertex AI (Gemini)**:
- Service: `IGeminiOcrService` in `Services/GeminiOcrService.cs`
- Auth: GCP Application Default Credentials (set via `gcloud auth application-default login`)
- Models: `gemini-2.5-flash`, `gemini-3-pro-preview`

**Claude AI**:
- Service: `IClaudeAiService` in `Services/ClaudeAiService.cs`
- API Key: Stored in `appsettings.json` → `Claude:ApiKey`
- Used for medicine information and chatbot functionality

**Cloud Storage**:
- Service: `ICloudStorageService` in `Services/CloudStorageService.cs`
- Bucket: `medconnect-images-dev` (dev), `suhamai-images` (prod)
- Upload pattern: Generate unique filename → Upload to GCS → Return public URL

**MongoDB**:
- Context: `IMongoDatabase` injected via DI
- Collections: `prescriptions`, `medicine_cache`, `chat_sessions`
- Connection string in `appsettings.json` → `ConnectionStrings:MongoDB`

## Quick Reference Files

**Backend Core**:
- [Program.cs](MedConnect.API/Program.cs) - DI registration, middleware pipeline
- [MedConnectDbContext.cs](MedConnect.API/Data/MedConnectDbContext.cs) - EF Core entities, relationships
- [AuthController.cs](MedConnect.API/Controllers/AuthController.cs) - Authentication patterns

**Frontend Core**:
- [router.dart](medconnect_app/lib/config/router.dart) - Navigation routes, role-based redirects
- [auth_provider.dart](medconnect_app/lib/core/providers/auth_provider.dart) - Auth state management
- [api_config.dart](medconnect_app/lib/config/api_config.dart) - Environment-based API URLs

**Documentation**:
- [QUICK_START.md](QUICK_START.md) - Full setup instructions
- [MULTI_MODEL_STRATEGY_GUIDE.md](MULTI_MODEL_STRATEGY_GUIDE.md) - AI model selection logic
- [FLUTTER_QUICK_REFERENCE.md](FLUTTER_QUICK_REFERENCE.md) - Flutter patterns and commands
- [NAVIGATION_ARCHITECTURE.md](NAVIGATION_ARCHITECTURE.md) - UI navigation flows

## Common Gotchas

1. **Cloud SQL Proxy Required**: Backend won't connect to database without proxy running locally
2. **MongoDB Connection Timeouts**: Use generous timeouts (60s connect, 5min socket) for reliability
3. **Flutter Provider Disposal**: Always dispose TextEditingControllers in stateful widgets
4. **CORS Issues**: Backend whitelists specific origins - add new domains to `AllowedOrigins` in Program.cs
5. **JWT Token Expiry**: Default 7 days, refresh token logic in AuthController
6. **Enum Serialization**: Use `[JsonConverter(typeof(JsonStringEnumConverter))]` for C# enums in DTOs
7. **Async All The Way**: Never mix async/sync - use `await` throughout, avoid `.Result`
8. **Migration Conflicts**: Always pull latest before creating new migrations to avoid merge conflicts
