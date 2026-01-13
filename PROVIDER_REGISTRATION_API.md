# Provider Registration API Documentation

## Overview
This API allows healthcare service providers (Doctors, Pharmacies, Labs) to register on the Suhamai platform through the website registration form at suhamai.com.

---

## Base URL
```
Production: https://api.suhamai.com
Development: http://localhost:5000
```

---

## Authentication
Provider registration is a **public endpoint** and does not require authentication.

---

## Register Healthcare Provider

### Endpoint
```http
POST /api/auth/register
```

### Description
Registers a new healthcare service provider (Doctor, Pharmacy, or Lab) on the Suhamai platform.

### Headers
```http
Content-Type: application/json
Accept: application/json
```

### Request Body

#### For Doctor Registration
```json
{
  "phone": "+919876543210",
  "password": "SecurePass@123",
  "role": "Doctor",
  "fullName": "Dr. Rajesh Kumar",
  "email": "rajesh.kumar@example.com",
  "specialization": "Cardiology",
  "licenseNumber": "MCI-12345-2024",
  "clinicName": "Heart Care Clinic",
  "clinicAddress": "123, MG Road, Bangalore",
  "city": "Bangalore",
  "pincode": "560001",
  "latitude": 12.9716,
  "longitude": 77.5946
}
```

#### For Pharmacy Registration
```json
{
  "phone": "+919876543211",
  "password": "SecurePass@123",
  "role": "Pharmacy",
  "fullName": "Pharmacy Manager Name",
  "email": "manager@apollopharmacy.com",
  "pharmacyName": "Apollo Pharmacy - Koramangala",
  "licenseNumber": "PHL-98765-2024",
  "address": "456, Hosur Road, Bangalore",
  "city": "Bangalore",
  "pincode": "560034",
  "latitude": 12.9352,
  "longitude": 77.6245
}
```

#### For Lab Registration
```json
{
  "phone": "+919876543212",
  "password": "SecurePass@123",
  "role": "Lab",
  "fullName": "Lab Manager Name",
  "email": "manager@thyrocare.com",
  "labName": "Thyrocare Diagnostics",
  "licenseNumber": "LAB-54321-2024",
  "address": "789, Whitefield Road, Bangalore",
  "city": "Bangalore",
  "pincode": "560066",
  "servicesOffered": ["Blood Test", "X-Ray", "MRI", "CT Scan"],
  "latitude": 12.9698,
  "longitude": 77.7500
}
```

### Request Parameters

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `phone` | string | Yes | Provider's phone number with country code (10-15 digits) |
| `password` | string | Yes | Strong password (min 8 chars, must include uppercase, lowercase, number, special char) |
| `role` | string | Yes | Provider type: `Doctor`, `Pharmacy`, or `Lab` |
| `fullName` | string | Yes | Full name of provider or manager |
| `email` | string | Yes | Valid email address |
| `specialization` | string | Yes* | Doctor's specialization (*Required for Doctor) |
| `licenseNumber` | string | Yes | Valid medical/pharmacy/lab license number |
| `clinicName` | string | No | Clinic/hospital name (for Doctor) |
| `pharmacyName` | string | No | Pharmacy business name |
| `labName` | string | No | Lab business name |
| `clinicAddress` | string | No | Complete clinic address (for Doctor) |
| `address` | string | No | Complete business address (for Pharmacy/Lab) |
| `city` | string | Yes | City name |
| `pincode` | string | Yes | 6-digit postal code |
| `servicesOffered` | array | No | List of services offered by lab |
| `latitude` | number | No | Location latitude (for map display) |
| `longitude` | number | No | Location longitude (for map display) |

### Validation Rules

#### Password Requirements
- Minimum 8 characters
- At least one uppercase letter
- At least one lowercase letter
- At least one number
- At least one special character (@, $, !, %, *, ?, &, #)

#### Phone Number
- Must include country code (e.g., +91 for India)
- 10-15 digits total
- Must be unique in the system

#### Email
- Valid email format
- Must be unique in the system

#### License Number
- Required for all provider types
- Format varies by type (MCI for doctors, PHL for pharmacy, LAB for labs)
- Must be unique in the system

---

## Success Response

### Status Code
```
201 Created
```

### Response Body
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
    "id": 123,
    "phone": "+919876543210",
    "email": "rajesh.kumar@example.com",
    "role": "Doctor",
    "isVerified": false,
    "profileId": 456
  }
}
```

### Response Fields

| Field | Type | Description |
|-------|------|-------------|
| `accessToken` | string | JWT access token (valid for 30 minutes) |
| `refreshToken` | string | JWT refresh token (valid for 7 days) |
| `user.id` | number | User account ID |
| `user.phone` | string | Registered phone number |
| `user.email` | string | Registered email |
| `user.role` | string | Provider role (Doctor/Pharmacy/Lab) |
| `user.isVerified` | boolean | Email/phone verification status |
| `user.profileId` | number | Provider profile ID (Doctor/Pharmacy/Lab record) |

---

## Error Responses

### 400 Bad Request - Validation Error
```json
{
  "error": "Validation failed",
  "details": [
    "Phone number is required",
    "Password must be at least 8 characters",
    "Invalid email format"
  ]
}
```

### 409 Conflict - Duplicate Entry
```json
{
  "error": "Phone number already registered"
}
```

```json
{
  "error": "Email already registered"
}
```

```json
{
  "error": "License number already registered"
}
```

### 500 Internal Server Error
```json
{
  "error": "Registration failed",
  "details": "Internal server error message"
}
```

---

## Example Requests

### cURL Example (Doctor)
```bash
curl -X POST https://api.suhamai.com/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "phone": "+919876543210",
    "password": "SecurePass@123",
    "role": "Doctor",
    "fullName": "Dr. Rajesh Kumar",
    "email": "rajesh.kumar@example.com",
    "specialization": "Cardiology",
    "licenseNumber": "MCI-12345-2024",
    "clinicName": "Heart Care Clinic",
    "city": "Bangalore",
    "pincode": "560001",
    "latitude": 12.9716,
    "longitude": 77.5946
  }'
```

### JavaScript/Fetch Example
```javascript
const registerProvider = async (formData) => {
  try {
    const response = await fetch('https://api.suhamai.com/api/auth/register', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'Accept': 'application/json'
      },
      body: JSON.stringify({
        phone: formData.phone,
        password: formData.password,
        role: formData.role,
        fullName: formData.fullName,
        email: formData.email,
        specialization: formData.specialization, // For Doctor
        licenseNumber: formData.licenseNumber,
        clinicName: formData.clinicName,
        city: formData.city,
        pincode: formData.pincode,
        latitude: formData.latitude,
        longitude: formData.longitude
      })
    });

    if (!response.ok) {
      const error = await response.json();
      throw new Error(error.error || 'Registration failed');
    }

    const data = await response.json();
    
    // Store tokens for authenticated requests
    localStorage.setItem('accessToken', data.accessToken);
    localStorage.setItem('refreshToken', data.refreshToken);
    
    return data;
  } catch (error) {
    console.error('Registration error:', error);
    throw error;
  }
};

// Usage
const formData = {
  phone: '+919876543210',
  password: 'SecurePass@123',
  role: 'Doctor',
  fullName: 'Dr. Rajesh Kumar',
  email: 'rajesh.kumar@example.com',
  specialization: 'Cardiology',
  licenseNumber: 'MCI-12345-2024',
  clinicName: 'Heart Care Clinic',
  city: 'Bangalore',
  pincode: '560001',
  latitude: 12.9716,
  longitude: 77.5946
};

registerProvider(formData)
  .then(response => {
    console.log('Registration successful:', response);
    // Redirect to provider dashboard
    window.location.href = '/provider/dashboard';
  })
  .catch(error => {
    console.error('Registration failed:', error);
    // Show error message to user
  });
```

### Axios Example
```javascript
import axios from 'axios';

const registerProvider = async (formData) => {
  try {
    const response = await axios.post(
      'https://api.suhamai.com/api/auth/register',
      {
        phone: formData.phone,
        password: formData.password,
        role: formData.role,
        fullName: formData.fullName,
        email: formData.email,
        specialization: formData.specialization,
        licenseNumber: formData.licenseNumber,
        clinicName: formData.clinicName,
        city: formData.city,
        pincode: formData.pincode,
        latitude: formData.latitude,
        longitude: formData.longitude
      },
      {
        headers: {
          'Content-Type': 'application/json',
          'Accept': 'application/json'
        }
      }
    );

    // Store tokens
    localStorage.setItem('accessToken', response.data.accessToken);
    localStorage.setItem('refreshToken', response.data.refreshToken);

    return response.data;
  } catch (error) {
    if (error.response) {
      // Server responded with error
      throw new Error(error.response.data.error || 'Registration failed');
    } else if (error.request) {
      // Request made but no response
      throw new Error('Network error. Please try again.');
    } else {
      throw new Error('Registration failed');
    }
  }
};
```

---

## Registration Flow

### 1. User Fills Registration Form
Website visitors at suhamai.com fill out the provider registration form with their details.

### 2. Frontend Validation
Before API call, validate:
- All required fields are filled
- Password meets complexity requirements
- Email format is valid
- Phone number format is valid
- License number format is appropriate for role

### 3. API Call
Submit the validated data to the registration endpoint.

### 4. Backend Processing
The API will:
1. Validate all input data
2. Check for duplicate phone/email/license
3. Hash the password securely (BCrypt)
4. Create user account
5. Create provider profile (Doctor/Pharmacy/Lab)
6. Generate JWT tokens
7. Return registration response

### 5. Post-Registration
After successful registration:
1. Store access and refresh tokens securely
2. Redirect user to provider dashboard
3. Display verification reminder (email/phone verification)
4. Allow provider to complete their profile

---

## Post-Registration Actions

### Email Verification (Optional)
After registration, providers should verify their email:
```http
POST /api/auth/verify-email
Authorization: Bearer {accessToken}
```

### Complete Profile
Providers can update additional details:
```http
PUT /api/doctors/{doctorId}
PUT /api/pharmacies/{pharmacyId}
PUT /api/labs/{labId}
Authorization: Bearer {accessToken}
```

### Upload Documents
Providers can upload license and certificates:
```http
POST /api/documents/upload
Authorization: Bearer {accessToken}
Content-Type: multipart/form-data
```

---

## Security Considerations

### Password Storage
- Passwords are hashed using BCrypt with work factor 11
- Plain text passwords are never stored

### Token Management
- Access tokens expire after 30 minutes
- Refresh tokens expire after 7 days
- Store tokens securely (localStorage for web, secure storage for mobile)
- Include access token in Authorization header for authenticated requests

### HTTPS Required
All API calls must be made over HTTPS in production to ensure data encryption.

### Rate Limiting
- Registration endpoint is rate-limited to 5 attempts per IP per hour
- Prevents abuse and automated registrations

### CORS Configuration
The API allows requests from:
- https://suhamai.com
- https://www.suhamai.com
- http://localhost:3000 (development)

---

## Testing

### Test Credentials
For testing in development environment, use:

**Test Doctor:**
- Phone: `9876543210`
- Password: `Doctor@123`

**Test Pharmacy:**
- Phone: `9876543212`
- Password: `Pharmacy@123`

**Test Lab:**
- Phone: `+918888888888`
- Password: `Lab@123`

### Postman Collection
Import the Postman collection for easy API testing:
```
File: MedConnect_API.postman_collection.json
```

---

## Support

### API Issues
For API-related issues, contact:
- Email: api-support@suhamai.com
- Slack: #api-support

### Website Integration Issues
For website integration issues:
- Email: web-dev@suhamai.com
- Documentation: https://docs.suhamai.com

### Emergency Contact
For critical production issues:
- Phone: +91-80-XXXX-XXXX
- Email: emergency@suhamai.com

---

## Changelog

### Version 1.0 (Current)
- Initial provider registration API
- Support for Doctor, Pharmacy, and Lab roles
- JWT authentication
- Location-based registration

### Planned Features
- OTP verification for phone numbers
- Email verification flow
- License document upload during registration
- Profile completion wizard
- Admin approval workflow
