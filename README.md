# 🚗 EGHSELHA (إغسلها) — On-Demand Mobile Car Wash Platform

[![.NET 8.0](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)](https://react.dev/)
[![Vite 8](https://img.shields.io/badge/Vite-8-646CFF?logo=vite&logoColor=white)](https://vitejs.dev/)
[![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-3.4-38B2AC?logo=tailwind-css&logoColor=white)](https://tailwindcss.com/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC292B?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

> **EGHSELHA** is a full-stack, on-demand and scheduled mobile car wash & detailing platform. It connects vehicle owners with certified, mobile-equipped technicians who travel directly to the customer's parked vehicle—eliminating the need to drive to or wait in line at traditional car washes.

---

## 📑 Table of Contents
- [Architecture Overview](#-architecture-overview)
- [Key Features](#-key-features)
  - [1. Authentication & Security](#1-authentication--security)
  - [2. Customer Portal](#2-customer-portal)
  - [3. Technician Portal](#3-technician-portal)
  - [4. Admin Portal](#4-admin-portal)
  - [5. Backend & Domain Engine](#5-backend--domain-engine)
- [Pricing Formula & Business Rules](#-pricing-formula--business-rules)
- [Technology Stack](#-technology-stack)
- [Project Structure](#-project-structure)
- [Getting Started & Local Setup](#-getting-started--local-setup)
- [Environment & Configuration](#-environment--configuration)
- [API Endpoints Overview](#-api-endpoints-overview)
- [Deployment](#-deployment)

---

## 🏛 Architecture Overview

The backend (`WebCarWash`) follows **Clean Architecture** and **Domain-Driven Design (DDD)** principles to cleanly separate domain entities, application contracts, infrastructure persistence, and HTTP API exposure:

```text
EGHSELHA/
├── WebCarWash/
│   ├── WebCarWash.Domain           # Entities, Domain Enums & Core Business Models
│   ├── WebCarWash.Application      # DTOs, Service Interfaces & Common Contracts
│   ├── WebCarWash.Infrastructure   # EF Core DbContext, Configurations, Repositories, Security & Migrations
│   └── WebCarWash.API              # ASP.NET Core 8 Web API Controllers, Swagger & DI
├── EGSELHA_Fontend/                # React 19 + Vite SPA (Landing, Auth, Customer, Technician & Admin Portals)
└── run-all.bat                     # One-click Windows script to launch Backend + Frontend
```

---

## 🌟 Key Features

### 1. Authentication & Security
* **Role-Based Access Control (RBAC)**: Supports `Customer`, `Technician`, and `Admin` roles via JWT Bearer tokens.
* **Google OAuth 2.0**: Seamless sign-in integration alongside standard email/password registration and login (`Login.jsx`, `Register.jsx`).
* **SMTP Email Notifications**: Configurable SMTP integration for transactional emails.

### 2. Customer Portal
* **Interactive Home & Dashboard (`CustomerHome.jsx`, `CustomerDashboard.jsx`)**:
  * Real-time active wash tracker banner for in-progress bookings.
  * Quick-booking flow with 1-click garage vehicle selection.
  * 4-Tier visual package cards with direct deep-linking to booking.
* **Smart Booking Engine (`CustomerBookWash.jsx`)**:
  * Dynamic pricing calculator responding in real-time to vehicle size multipliers, add-ons, distance/surge fees, and subscription discounts.
  * Utility requirement validation (water/electricity mobile van dispatch).
  * **Fast Track** (on-demand) vs. **Scheduled** time-slot picker.
  * Interactive **Leaflet** map & saved address selection with gate/parking notes.
* **Booking, Upsells & Invoice Management (`CustomerBookings.jsx`)**:
  * Mandatory **200 EGP** upfront deposit confirmation flow.
  * Live booking lifecycle tracking (`PENDING` ➔ `DEPOSIT_PAID` ➔ `DISPATCHED` ➔ `ARRIVED` ➔ `WASHING` ➔ `COMPLETED`).
  * On-site **Inspection Upsell** decision banner (Approve or Decline technician extra-charge requests).
  * Electronic invoice viewer.
* **Garage & Profile Manager (`CustomerVehicles.jsx`, `CustomerProfile.jsx`)**:
  * Vehicle registration with size categorization (`Sedan`, `SUV`, `Truck/Van`).
  * Saved parking locations and cascade deletion synchronization.
* **Reviews & Loyalty Points (`CustomerReviews.jsx`)**:
  * Multi-metric feedback rating, quality tags, technician tipping, and **Loyalty Points** rewards.

### 3. Technician Portal
* **Technician Dashboard (`Dashboard.jsx`)**:
  * Online/Offline availability toggle with GPS coordinate broadcasting.
  * Real-time **Job Offer** dispatch with acceptance/rejection countdown.
  * Daily earnings and acceptance rate KPI widgets.
* **Job Execution & PhotoQA (`Jobs.jsx`, `JobDetails.jsx`)**:
  * Step-by-step workflow: `On The Way` ➔ `Arrived` ➔ `Start Wash` ➔ `Completed`.
  * Pre-wash and post-wash **PhotoQA** audit uploads.
  * On-site inspection extra-charge upsell proposals (`InspectionUpsell`).
* **Earnings, Notifications & Profile (`Earnings.jsx`, `Notifications.jsx`, `Profile.jsx`, `SettingsPage.jsx`)**:
  * Breakdown of completed wash earnings and customer tips.
  * Payout request tracking and real-time notifications.

### 4. Admin Portal
* **Operations Overview (`AdminDashboard.jsx`)**: Platform-wide KPIs, revenue, and active bookings monitoring.
* **Bookings & Customers (`AdminBookings.jsx`, `AdminCustomers.jsx`)**: Full booking lifecycle oversight and customer account management.
* **Technician Onboarding & Management (`AdminTechnicians.jsx`)**: Review `TechnicianApplication` and `TechnicianDocument` submissions, approve/reject technicians, and monitor status.
* **Service Catalog & Zones (`AdminCatalogZones.jsx`)**: Manage `ServicePackage`, `AddOn` pricing, and active `ServiceZone` coverage areas.
* **Disputes & Payouts (`AdminDisputes.jsx`, `AdminPayouts.jsx`)**: Resolve customer/technician disputes and approve technician payout requests.

### 5. Backend & Domain Engine
* **Entity Framework Core 8** with **Microsoft SQL Server** persistence and migrations.
* **22 Domain Entities** including `Booking`, `Vehicle`, `Customer`, `Technician`, `TechnicianApplication`, `ServicePackage`, `AddOn`, `ServiceZone`, `JobOffer`, `InspectionUpsell`, `PhotoQA`, `Payment`, `Payout`, `Invoice`, `Dispute`, `Review`, `Point`, and `Notification`.
* **AutoMapper** for clean DTO-to-Entity mapping.
* Interactive **Swagger / OpenAPI** documentation.

---

## 💰 Pricing Formula & Business Rules

All prices follow the deterministic formula:

$$\text{Final Price} = \Big[ \big(\text{Base Package Price} \times \text{Vehicle Multiplier}\big) + \text{Add-Ons Subtotal} + \big(\text{Distance Fee} \times \text{Surge Multiplier}\big) \Big] \times \text{Plan Discount}$$

### Detailing Packages
| Package | Base Price | Duration | Utilities Required | Highlights |
| :--- | :--- | :--- | :--- | :--- |
| **Basic Wash** | **200 EGP** | 30 mins | Water | Snow Foam, Pressure Rinse, Glass & Tire Gloss |
| **Premium Wash** | **350 EGP** | 60 mins | None (Waterless/Eco) | Cabin Vacuum, Dashboard Dressing, Spray Wax Sealant |
| **Deep Clean** | **500 EGP** | 90 mins | Water + Electricity | Steam Upholstery Extraction, AC Sanitizing |
| **Ultimate Detail** | **700 EGP** | 140 mins | Water + Electricity + Garage | Clay Bar Decontamination, Machine Polish, 6-Mo Ceramic |

### Vehicle Size Multipliers & Plan Discounts
* **Sedan**: `1.0×` | **SUV / Crossover**: `1.25×` | **Truck / Van**: `1.50×`
* **One-Time (Fast Track / Scheduled)**: `0%` discount
* **Weekly Subscription**: `10%` discount | **Monthly Subscription**: `15%` discount
* **Mandatory Upfront Deposit**: `200 EGP` (applied toward the final bill upon completion)

---

## 🛠 Technology Stack

### Frontend (`EGSELHA_Fontend`)
- **Framework**: React 19.3 + Vite 8.3
- **Routing**: React Router DOM 7.18
- **Styling & Icons**: Tailwind CSS 3.4, Lucide React
- **Maps**: Leaflet 1.9

### Backend (`WebCarWash`)
- **Framework**: ASP.NET Core 8.0 Web API
- **ORM & Database**: Entity Framework Core 8.0 + Microsoft SQL Server
- **Auth & Mapping**: JWT Bearer Authentication, AutoMapper 12
- **API Docs**: Swashbuckle / Swagger

---

## 📁 Project Structure

```bash
EGHSELHA-main/
├── WebCarWash/
│   ├── WebCarWash.Domain/
│   │   ├── Entities/               # 22 Domain Entities (Booking, Vehicle, Dispute, Payout, etc.)
│   │   └── Enums/                  # 14 Domain Enums (BookingStatus, UserRole, VehicleSize, etc.)
│   ├── WebCarWash.Application/
│   │   ├── Common/                 # Shared helpers & responses
│   │   ├── DTOs/                   # Request/Response Data Transfer Objects
│   │   └── Interfaces/             # Service & Repository contracts
│   ├── WebCarWash.Infrastructure/
│   │   ├── ConfigurationClass/     # EF Core Fluent API entity configurations
│   │   ├── Data/                   # ApplicationDbContext & Seeders
│   │   ├── Migrations/             # EF Core database migrations
│   │   ├── Repositories/           # Data access implementations
│   │   ├── Security/               # JWT & password hashing utilities
│   │   └── Services/               # Business logic & email services
│   └── WebCarWash.API/
│       ├── Controllers/            # Auth, Customers, Technicians, Admins, Test
│       └── Program.cs              # Middleware, CORS, JWT, Swagger & DI setup
├── EGSELHA_Fontend/
│   ├── public/                     # Static assets & demo media
│   └── src/
│       ├── component/              # Shared UI components
│       ├── context/                # React Context providers (Auth, Customer, Technician)
│       ├── layouts/                # Role-based layouts
│       ├── pages/
│       │   ├── auth/               # Login, Register
│       │   ├── customer/           # Home, Dashboard, BookWash, Bookings, Vehicles, Profile, Reviews
│       │   ├── technician/         # Dashboard, Jobs, JobDetails, Earnings, Notifications, Profile, Settings
│       │   └── admin/              # Dashboard, Bookings, Customers, Technicians, CatalogZones, Disputes, Payouts
│       ├── routes/                 # Protected & role-based routing
│       └── services/               # API client & endpoint wrappers
├── app-mockup.html                 # Interactive UI/UX mockup
└── run-all.bat                     # Windows quick-start launcher
```

---

## 🚀 Getting Started & Local Setup

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js (v18+)](https://nodejs.org/) & `npm`
- [Microsoft SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (LocalDB or SQL Server Express/Developer)

### Quick Start (Windows)
You can launch both the Backend API and Frontend dev server together using the included batch script:
```bash
run-all.bat
```
* **Frontend**: `http://localhost:5173`
* **Backend Swagger**: `http://localhost:58300/swagger`

### Manual Setup

#### 1. Backend (`WebCarWash`)
```bash
cd WebCarWash/WebCarWash.API
dotnet restore
dotnet ef database update --project ../WebCarWash.Infrastructure
dotnet run
```

#### 2. Frontend (`EGSELHA_Fontend`)
```bash
cd EGSELHA_Fontend
npm install
cp .env.example .env
npm run dev
```

---

## ⚙ Environment & Configuration

### Frontend (`EGSELHA_Fontend/.env`)
```env
VITE_API_ORIGIN=http://localhost:58300
VITE_GOOGLE_CLIENT_ID=your-google-oauth-client-id
```

### Backend (`WebCarWash/WebCarWash.API/appsettings.json`)
Refer to `appsettings.Production.example.json` for all required sections:
- `ConnectionStrings:DefaultConnection` — SQL Server connection string
- `Jwt` — `Issuer`, `Audience`, `Key`, `ExpirationMinutes`
- `AdminSeed` — Initial admin account credentials
- `Smtp` — Email server settings for notifications
- `Cors` — `AllowedOrigins` & `AllowVercelPreviews`

---

## 📡 API Endpoints Overview

| Controller | Base Route | Responsibility |
| :--- | :--- | :--- |
| `AuthController` | `/api/auth` | Registration, Login, Google OAuth, JWT issuance |
| `CustomersController` | `/api/customers` | Vehicles, Saved Addresses, Bookings, Upsell responses, Reviews |
| `TechniciansController` | `/api/technicians` | Availability/GPS, Job Offers, Wash Lifecycle, PhotoQA, Upsells, Earnings |
| `AdminsController` | `/api/admins` | Dashboard KPIs, Catalog/Zones, Technician Approval, Disputes, Payouts |
| `TestController` | `/api/test` | Health & connectivity checks |

Explore and test all endpoints interactively via Swagger UI at `/swagger`.

---

## 🌐 Deployment

* **Frontend**: Configured for **Vercel** (`EGSELHA_Fontend/vercel.json`).
* **Backend**: Ready for **MonsterASP.NET** or any ASP.NET Core 8 hosting with SQL Server (see `appsettings.Production.example.json`).
