<div align="center">

<img src="https://capsule-render.vercel.app/api?type=waving&color=0:0F172A,50:0284C7,100:38BDF8&height=200&section=header&text=EGHSELHA%20%C2%B7%20%D8%A5%D8%BA%D8%B3%D9%84%D9%87%D8%A7&fontSize=48&fontColor=FFFFFF&fontAlignY=38&desc=On-Demand%20%26%20Scheduled%20Mobile%20Car%20Detailing%20Platform&descAlignY=60&descSize=16&animation=fadeIn" width="100%" alt="EGHSELHA Header Wave" />

<a href="https://github.com/Abdallah-ElMala/EGHSELHA">
  <img src="https://readme-typing-svg.demolab.com?font=Fira+Code&weight=600&size=22&pause=1000&color=38BDF8&center=true&vCenter=true&width=650&lines=On-Demand+%26+Scheduled+Mobile+Car+Wash;Stop+Driving+to+the+Car+Wash.;Let+the+Car+Wash+Drive+to+You.;Built+with+.NET+8+%2B+React+19+%2B+SQL+Server" alt="Typing SVG" />
</a>

<br/>

[![.NET 8.0](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React 19](https://img.shields.io/badge/React-19-20232A?style=for-the-badge&logo=react&logoColor=61DAFB)](https://react.dev/)
[![Vite 8](https://img.shields.io/badge/Vite-8-646CFF?style=for-the-badge&logo=vite&logoColor=white)](https://vitejs.dev/)
[![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-3.4-0F172A?style=for-the-badge&logo=tailwind-css&logoColor=38BDF8)](https://tailwindcss.com/)
[![SQL Server](https://img.shields.io/badge/SQL_Server-CC292B?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![JWT Auth](https://img.shields.io/badge/JWT-Auth-000000?style=for-the-badge&logo=jsonwebtokens&logoColor=white)](https://jwt.io/)
[![License: MIT](https://img.shields.io/badge/License-MIT-F59E0B?style=for-the-badge)](https://opensource.org/licenses/MIT)

<br/>

<img src="https://skillicons.dev/icons?i=dotnet,cs,react,vite,tailwind,git,github" alt="Tech Stack" />

<br/><br/>

[**🎬 Watch Demo**](https://drive.google.com/file/d/1cKFdiFG4ARXTI-QmEt6-MHNfZxSqBXdj/view?usp=drive_link) • [**🏛 Architecture**](#-architecture-overview) • [**⚙️ Engineering**](#-engineering-decisions--challenges) • [**💰 Pricing**](#-pricing-formula--business-rules) • [**🚀 Quick Start**](#-getting-started) • [**🗺 Roadmap**](#-roadmap)

</div>

---

> **EGHSELHA** is a full-stack mobile car detailing platform built with **ASP.NET Core 8 (Clean Architecture)** and **React 19 + Vite**. It connects vehicle owners with certified, mobile-equipped technicians who travel directly to a customer's parked vehicle—handling live GPS dispatch, dynamic pricing, PhotoQA verification, on-site upsells, and admin oversight.

---

## ✨ Engineering Highlights

- **Clean Architecture & DDD:** 4-layer .NET 8 solution (`Domain`, `Application`, `Infrastructure`, `API`) with **22 Entities** and **14 Enums**.
- **Dual Authentication:** JWT Bearer tokens + **Google OAuth 2.0** with strict role-based routing (`Customer`, `Technician`, `Admin`).
- **Live GPS & Interactive Maps:** Real-time technician coordinate broadcasting & **Leaflet** map pinning.
- **Accountability & Trust:** Mandatory before/after **PhotoQA** uploads, on-site **InspectionUpsell** approval flow, and **Dispute** resolution.

---

## 🎬 Demo & Preview

<div align="center">

[![Watch Full Demo Video](https://img.shields.io/badge/▶_Watch_Full_Demo_Video-Google_Drive-4285F4?style=for-the-badge&logo=googledrive&logoColor=white)](https://drive.google.com/file/d/1cKFdiFG4ARXTI-QmEt6-MHNfZxSqBXdj/view?usp=drive_link)

</div>

<br/>

| Landing & Brand Experience | Treatment Menu & Pricing |
| :---: | :---: |
| <img src="docs/screenshots/01-landing.jpg" alt="Landing Page" width="100%"/> | <img src="docs/screenshots/02-services.jpg" alt="Treatment Menu" width="100%"/> |

| Live GPS Van Tracking | Role-Based Onboarding |
| :---: | :---: |
| <img src="docs/screenshots/04-live-tracking.jpg" alt="Live GPS Tracking" width="100%"/> | <img src="docs/screenshots/03-register.jpg" alt="Create Account" width="100%"/> |

<div align="center">
  <b>Pay After Inspection</b><br/><br/>
  <img src="docs/screenshots/05-payment.jpg" alt="Payment Flow" width="75%"/>
</div>

> [!TIP]
> A local copy of the demo video is also included in the repository at [`EGSELHA_Fontend/public/eghselha-demo.mp4`](EGSELHA_Fontend/public/eghselha-demo.mp4).

---

## 🔄 How It Works (Booking Lifecycle)

```mermaid
flowchart LR
    A["1. Book & Pin Location\n(Fast Track / Scheduled)"] --> B["2. Pay 200 EGP Deposit\n(DEPOSIT_PAID)"]
    B --> C["3. Technician Dispatched\n(DISPATCHED)"]
    C --> D["4. Arrival & Pre-Wash PhotoQA\n(ARRIVED)"]
    D --> E["5. Optional On-Site Upsell\n(Customer Approves/Declines)"]
    E --> F["6. Wash & Post-Wash PhotoQA\n(WASHING ➔ COMPLETED)"]
    F --> G["7. Invoice, Review & Loyalty Points"]
```

---

## 🎭 Three Portals. One Ecosystem.

<table>
<tr>
<td width="33%" valign="top">

### 🧼 Customer Portal
- **Virtual Garage**: Save vehicles (`Sedan`, `SUV`, `Truck/Van`) & parking spots with gate notes.
- **Smart Booking**: Interactive **Leaflet** map, utility checks, & live price calculator.
- **Live Tracking**: Real-time status from `PENDING` to `COMPLETED`.
- **On-Site Upsells**: Approve or decline technician extra-charge requests.
- **Reviews & Loyalty**: Rate, tip, and earn loyalty points.

</td>
<td width="33%" valign="top">

### 🧰 Technician Portal
- **GPS Availability**: Go online/offline with live coordinate broadcasting.
- **Job Offers**: Accept or reject incoming wash requests in real time.
- **Guided Workflow**: `On The Way` ➔ `Arrived` ➔ `Start Wash` ➔ `Completed`.
- **PhotoQA**: Mandatory before & after wash photo verification.
- **Earnings & Payouts**: Track completed jobs, tips, and payout requests.

</td>
<td width="33%" valign="top">

### 🛡️ Admin Portal
- **Operations KPIs**: Monitor revenue, active bookings, and platform health.
- **Tech Onboarding**: Review `TechnicianApplication` & `TechnicianDocument` files.
- **Catalog & Zones**: Manage `ServicePackage`, `AddOn` pricing, & `ServiceZone` areas.
- **Disputes**: Resolve customer/technician disputes fairly.
- **Payouts**: Approve and track technician payout disbursements.

</td>
</tr>
</table>

---

## 💰 Pricing Formula & Business Rules

$$\text{Final Price} = \Big[ \big(\text{Base Package Price} \times \text{Vehicle Multiplier}\big) + \text{Add-Ons Subtotal} + \big(\text{Distance Fee} \times \text{Surge Multiplier}\big) \Big] \times \text{Plan Discount}$$

| Package | Base Price | Duration | Utilities Required | Highlights |
| :--- | :---: | :---: | :--- | :--- |
| **Basic Wash** | **200 EGP** | 30 min | Water | Snow Foam, Pressure Rinse, Glass & Tire Gloss |
| **Premium Wash** | **350 EGP** | 60 min | None (Waterless/Eco) | Cabin Vacuum, Dashboard Dressing, Spray Wax Sealant |
| **Deep Clean** | **500 EGP** | 90 min | Water + Electricity | Steam Upholstery Extraction, AC Sanitizing |
| **Ultimate Detail** | **700 EGP** | 140 min | Water + Elec + Garage | Clay Bar Decontamination, Machine Polish, 6-Mo Ceramic |

- **Vehicle Multipliers:** `Sedan (1.0×)` • `SUV / Crossover (1.25×)` • `Truck / Van (1.50×)`
- **Plan Discounts:** `One-Time (0%)` • `Weekly Subscription (10% OFF)` • `Monthly Subscription (15% OFF)`

> [!IMPORTANT]
> A mandatory **200 EGP** upfront deposit is required to confirm any booking and is applied toward the final bill upon completion.

---

## 🗄️ Core Domain Model (ERD)

```mermaid
erDiagram
    CUSTOMER ||--o{ VEHICLE : owns
    CUSTOMER ||--o{ BOOKING : places
    VEHICLE ||--o{ BOOKING : "washed in"
    SERVICE_PACKAGE ||--o{ BOOKING : defines
    BOOKING ||--o{ BOOKING_ADDON : includes
    ADDON ||--o{ BOOKING_ADDON : "added to"
    TECHNICIAN ||--o{ BOOKING : fulfills
    TECHNICIAN ||--o{ JOB_OFFER : receives
    BOOKING ||--o{ PHOTO_QA : "verified by"
    BOOKING ||--o{ INSPECTION_UPSELL : "has upsells"
    BOOKING ||--o| PAYMENT : "paid via"
    BOOKING ||--o| INVOICE : generates
    BOOKING ||--o| REVIEW : "rated by"
    BOOKING ||--o| DISPUTE : "may trigger"
    TECHNICIAN ||--o{ PAYOUT : requests
```

---

## ⚙️ Engineering Decisions & Challenges

- **Clean Architecture & Separation of Concerns:** Isolating `Domain` (22 entities, 14 enums) from `Infrastructure` (EF Core 8, SMTP, JWT) keeps business rules testable and independent of database or framework changes.
- **Backend-Authoritative Pricing:** All package multipliers, add-on subtotals, distance/surge fees, and subscription discounts are recalculated server-side on booking creation to prevent client-side price tampering.
- **Job Offer Concurrency:** Technician job acceptance validates booking state atomically in the backend so multiple technicians cannot claim the same `PENDING` / `DEPOSIT_PAID` booking simultaneously.
- **Accountability by Design:** Enforcing pre-wash and post-wash `PhotoQA` uploads, customer-approved `InspectionUpsell` requests, and a structured `Dispute` workflow protects both customers and technicians.

---

## 🏛 Architecture Overview

```mermaid
flowchart TB
    FE["React 19 + Vite SPA\n(Customer • Technician • Admin)"] -->|HTTPS / JWT / OAuth| API["WebCarWash.API\n(ASP.NET Core 8 Controllers & Swagger)"]
    API --> APP["WebCarWash.Application\n(DTOs & Service Contracts)"]
    APP --> DOM["WebCarWash.Domain\n(22 Entities & 14 Enums)"]
    API --> INF["WebCarWash.Infrastructure\n(EF Core 8 • Repositories • JWT • SMTP)"]
    INF --> DB[("Microsoft SQL Server")]
```

<details>
<summary><b>📁 Click to expand full Project Structure</b></summary>

```bash
EGHSELHA-main/
├── WebCarWash/
│   ├── WebCarWash.Domain/          # 22 Entities & 14 Enums
│   ├── WebCarWash.Application/     # DTOs, Interfaces & Common
│   ├── WebCarWash.Infrastructure/  # Data, Migrations, Repositories, Security & Services
│   └── WebCarWash.API/             # Controllers (Auth, Customers, Technicians, Admins, Test)
├── EGSELHA_Fontend/
│   ├── public/                     # Static assets & demo media
│   └── src/
│       ├── component/              # Reusable UI components
│       ├── context/                # Auth, Customer & Technician Contexts
│       ├── layouts/                # Role-based layouts
│       ├── pages/
│       │   ├── auth/               # Login, Register (Email + Google OAuth)
│       │   ├── customer/           # Home, Dashboard, BookWash, Bookings, Vehicles, Profile, Reviews
│       │   ├── technician/         # Dashboard, Jobs, JobDetails, Earnings, Notifications, Profile, Settings
│       │   └── admin/              # Dashboard, Bookings, Customers, Technicians, CatalogZones, Disputes, Payouts
│       ├── routes/                 # Protected & role-based routing
│       └── services/               # API client & endpoint wrappers
├── docs/
│   └── screenshots/                # README preview screenshots
├── app-mockup.html                 # Interactive UI/UX mockup
└── run-all.bat                     # Windows 1-click launcher
```

</details>

---

## 🚀 Getting Started

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js (v18+)](https://nodejs.org/) & `npm`
- [Microsoft SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)

### ⚡ 1-Click Launch (Windows)
```bash
run-all.bat
```
- **Frontend:** `http://localhost:5173`
- **Backend Swagger:** `http://localhost:58300/swagger`

### 🛠 Manual Setup

<details>
<summary><b>Backend & Frontend manual commands + Environment variables</b></summary>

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

#### 3. Environment Configuration
- **Frontend (`EGSELHA_Fontend/.env`):**
  ```env
  VITE_API_ORIGIN=http://localhost:58300
  VITE_GOOGLE_CLIENT_ID=your-google-oauth-client-id
  ```
- **Backend (`WebCarWash/WebCarWash.API/appsettings.json`):** See `appsettings.Production.example.json` for `ConnectionStrings`, `Jwt`, `AdminSeed`, `Smtp`, and `Cors`.

</details>

> [!NOTE]
> The backend automatically seeds initial catalog data (packages, add-ons, service zones) and demo accounts on startup so you can explore all three portals immediately.

### 🔑 Demo Accounts (Local Development)
| Role | Email | Password |
| :--- | :--- | :--- |
| **Admin** | `admin@yourdomain.com` | *Configured in `AdminSeed`* |
| **Customer** | `customer@eghselha.test` | *Register via UI or `/api/auth`* |
| **Technician** | `tech@eghselha.test` | *Register & approve via Admin* |

---

## 📡 API Endpoints

| Controller | Base Route | Responsibility |
| :--- | :--- | :--- |
| `AuthController` | `/api/auth` | Registration, Login, Google OAuth, JWT issuance |
| `CustomersController` | `/api/customers` | Vehicles, Saved Addresses, Bookings, Upsell responses, Reviews |
| `TechniciansController` | `/api/technicians` | Availability/GPS, Job Offers, Wash Lifecycle, PhotoQA, Upsells, Earnings |
| `AdminsController` | `/api/admins` | Dashboard KPIs, Catalog/Zones, Technician Approval, Disputes, Payouts |
| `TestController` | `/api/test` | Health & connectivity checks |

---

## 🗺 Roadmap

- [ ] **Real-Time WebSockets (SignalR):** Upgrade live GPS tracking and job offer notifications from polling to instant push updates.
- [ ] **Payment Gateway Integration:** Connect Paymob / Stripe for live 200 EGP deposit processing and automated technician payouts.
- [ ] **Docker Compose Setup:** Single-command `docker compose up` orchestration for SQL Server, .NET 8 API, and React frontend.
- [ ] **Automated CI/CD & Testing:** GitHub Actions pipeline for backend unit/integration tests and frontend build verification.

---

<div align="center">
  <sub>Built with ❤️ using ASP.NET Core 8 & React 19 • Ready for Vercel & MonsterASP.NET</sub>
  <br/><br/>
  <img src="https://capsule-render.vercel.app/api?type=waving&color=0:0F172A,50:0284C7,100:38BDF8&height=110&section=footer" width="100%" alt="EGHSELHA Footer Wave" />
</div>
