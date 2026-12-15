# EGHSELHA (إغسلها) — RESTful API Documentation

- **Production Base URL:** `https://eghselha.tryasp.net`
- **Local Development URL:** `http://localhost:58300`
- **Interactive Swagger UI:** `https://eghselha.tryasp.net/swagger`
- **Authentication Scheme:** `Bearer <JWT_Access_Token>` (`Authorization` header)

---

## 1. Health & Diagnostics

| Method | Endpoint | Auth | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/health` | Public | Returns API health status and UTC timestamp |
| `GET` | `/api/Test` | Public | Basic connectivity check |

---

## 2. Authentication & Security (`/api/Auth`)

| Method | Endpoint | Auth | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/Auth/login` | Public | Authenticate with email & password; returns JWT + Refresh Token (or 2FA challenge) |
| `POST` | `/api/Auth/register-customer` | Public | Validate customer registration and send 6-digit 2-minute Email OTP (deferred DB creation) |
| `POST` | `/api/Auth/register-technician` | Public | Validate technician registration and send 6-digit 2-minute Email OTP |
| `POST` | `/api/Auth/send-email-confirmation` | Public | Resend 6-digit Email OTP verification code |
| `POST` | `/api/Auth/confirm-email` | Public | Verify 6-digit OTP and activate/create account in SQL Server |
| `POST` | `/api/Auth/forgot-password` | Public | Send 6-digit password reset code to user's email |
| `POST` | `/api/Auth/verify-reset-code` | Public | Verify password reset OTP before unlocking new password fields |
| `POST` | `/api/Auth/reset-password` | Public | Save new password after OTP verification |
| `POST` | `/api/Auth/google-login` | Public | Authenticate via Google OAuth `IdToken` |
| `POST` | `/api/Auth/refresh-token` | Public | Rotate Refresh Token and issue fresh JWT Access Token |
| `POST` | `/api/Auth/revoke-token` | Public | Revoke an active refresh token |
| `POST` | `/api/Auth/logout` | Authenticated | Sign out and invalidate current refresh token |
| `POST` | `/api/Auth/2fa/verify` | Public | Verify 2FA login code |
| `POST` | `/api/Auth/2fa/toggle` | Authenticated | Enable or disable Two-Factor Authentication |
| `GET` | `/api/Auth/me` | Authenticated | Return current authenticated user profile & role |

---

## 3. Customer Portal (`/api/Customers`)
> Requires Role: `Customer` (or `Admin`), except `catalog` which is public.

| Method | Endpoint | Auth | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/Customers/catalog` | Public | Fetch live Service Packages, Add-Ons, and 13 active Service Zones |
| `GET` | `/api/Customers/profile` | Customer | Get customer profile, wallet balance, loyalty points, and saved addresses |
| `PUT` | `/api/Customers/profile` | Customer | Update customer name, phone, and gate notes |
| `POST` | `/api/Customers/wallet/topup` | Customer | Top up customer internal wallet balance |
| `GET` | `/api/Customers/vehicles` | Customer | List all vehicles in customer's digital garage |
| `POST` | `/api/Customers/vehicles` | Customer | Register a new vehicle (Make, Model, Year, Color, Plate, SizeType) |
| `DELETE` | `/api/Customers/vehicles/{id}` | Customer | Delete vehicle and cascade-clean associated bookings |
| `GET` | `/api/Customers/bookings` | Customer | Retrieve customer booking history with technician & invoice info |
| `POST` | `/api/Customers/bookings` | Customer | Create a new car wash booking with deterministic pricing calculation |
| `GET` | `/api/Customers/bookings/{id}` | Customer | Get full details of a single booking |
| `POST` | `/api/Customers/bookings/{id}/cancel` | Customer | Cancel booking (free before dispatch or within 2-min grace window) |
| `DELETE` | `/api/Customers/bookings/{id}` | Customer | Delete/cancel booking (alias) |
| `POST` | `/api/Customers/bookings/{id}/deposit` | Customer | Pay mandatory 200 EGP upfront deposit |
| `POST` | `/api/Customers/bookings/{id}/upsell` | Customer | Approve or decline technician on-site inspection upsell |
| `POST` | `/api/Customers/bookings/{id}/dispute` | Customer | Open a quality dispute with evidence |
| `POST` | `/api/Customers/bookings/{id}/review` | Customer | Submit 3-metric rating, comment, and technician tip (+50 loyalty points) |
| `GET` | `/api/Customers/reviews` | Customer | Retrieve all reviews submitted by the customer |
| `POST` | `/api/Customers/addresses` | Customer | Save a new parking address |
| `DELETE` | `/api/Customers/addresses` | Customer | Remove a saved parking address |

---

## 4. Technician Portal (`/api/Technicians`)
> Requires Role: `Technician` (or `Admin`).

| Method | Endpoint | Auth | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/Technicians/dashboard` | Technician | Get today's KPIs, earnings, active job, and weekly performance |
| `GET` | `/api/Technicians/jobs` | Technician | List assigned jobs filtered by status or search query |
| `GET` | `/api/Technicians/jobs/{id}` | Technician | Get full job details, customer location, and vehicle info |
| `PUT` | `/api/Technicians/jobs/{id}/status` | Technician | Advance job status (`ON_THE_WAY`, `WASHING`, `COMPLETED`) with PhotoQA gates |
| `PUT` | `/api/Technicians/jobs/{id}/arrived` | Technician | Mark technician arrived & credit 50% advance payout (35% of order) immediately |
| `POST` | `/api/Technicians/jobs/{id}/photos` | Technician | Attach PhotoQA metadata (GPS + timestamp) |
| `POST` | `/api/Technicians/jobs/{id}/photos/upload` | Technician | Upload compressed WebP inspection photo (`6 Before` / `6 After`) |
| `GET` | `/api/Technicians/jobs/{id}/photos` | Technician | Retrieve PhotoQA gallery for a booking |
| `POST` | `/api/Technicians/jobs/{id}/upsell` | Technician | Submit on-site inspection upsell proposal with evidence photo |
| `GET` | `/api/Technicians/jobs/{id}/upsell` | Technician | View upsell status for a booking |
| `GET` | `/api/Technicians/earnings` | Technician | Get available balance, advances, completed shares, and tips |
| `POST` | `/api/Technicians/payout` | Technician | Request payout via Instapay, Vodafone Cash, or Bank Transfer |
| `GET` | `/api/Technicians/payouts` | Technician | List technician payout request history |
| `GET` | `/api/Technicians/offers` | Technician | Poll active 30-min pending job offers with UTC countdown |
| `POST` | `/api/Technicians/offers/{id}/respond` | Technician | Accept or decline a job offer (atomic lock expires other offers) |
| `GET` | `/api/Technicians/profile` | Technician | Get technician profile, van details, and verified equipment |
| `PUT` | `/api/Technicians/profile` | Technician | Update technician profile and vehicle details |
| `GET` | `/api/Technicians/settings` | Technician | Get notification preferences |
| `PUT` | `/api/Technicians/settings` | Technician | Update notification preferences |
| `GET` | `/api/Technicians/notifications` | Technician | Fetch technician notifications |
| `POST` | `/api/Technicians/notifications/read-all` | Technician | Mark all notifications as read |
| `PUT` | `/api/Technicians/location` | Technician | Broadcast real-time GPS coordinates |
| `PUT` | `/api/Technicians/availability` | Technician | Toggle Online / Offline availability |

---

## 5. Admin Control Room (`/api/Admins`)
> Requires Role: `Admin` only.

| Method | Endpoint | Auth | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/Admins/dashboard` | Admin | Platform-wide revenue, active bookings, online vans, and KPIs |
| `GET` | `/api/Admins/bookings` | Admin | List all bookings with full customer, technician, and PhotoQA audit details |
| `PUT` | `/api/Admins/bookings/{id}/assign` | Admin | Manually assign a technician to a booking |
| `PUT` | `/api/Admins/bookings/{id}/status` | Admin | Override booking status |
| `GET` | `/api/Admins/technicians` | Admin | List all technicians, balances, and onboarding applications |
| `PUT` | `/api/Admins/technicians/{id}/availability` | Admin | Enable or suspend a technician |
| `PUT` | `/api/Admins/technicians/{id}/application` | Admin | Approve or reject technician onboarding application |
| `GET` | `/api/Admins/customers` | Admin | List all registered customers |
| `GET` | `/api/Admins/catalog` | Admin | View all service packages and add-ons |
| `PUT` | `/api/Admins/packages/{id}` | Admin | Dynamically update package pricing, duration, or utility requirements |
| `PUT` | `/api/Admins/addons/{id}` | Admin | Dynamically update add-on pricing or active status |
| `GET` | `/api/Admins/zones` | Admin | List all service zones |
| `POST` | `/api/Admins/zones` | Admin | Create a new service zone |
| `PUT` | `/api/Admins/zones/{id}` | Admin | Update zone surcharge, peak multiplier, or status |
| `GET` | `/api/Admins/disputes` | Admin | List customer quality disputes with PhotoQA evidence |
| `POST` | `/api/Admins/disputes/{id}/resolve` | Admin | Resolve dispute and issue refund/notes |
| `GET` | `/api/Admins/payouts` | Admin | List technician payout requests |
| `POST` | `/api/Admins/payouts/{id}/process` | Admin | Approve or reject payout (refunds balance automatically on rejection) |
