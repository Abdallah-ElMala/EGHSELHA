<a name="top"></a>

<div align="center">

<img src="./eghselha-hero.svg" alt="EGHSELHA — Mobile Automotive Atelier" width="100%" />

<p>
  <a href="https://eghselha.vercel.app/">
    <img src="https://img.shields.io/badge/Live_Demo-eghselha.vercel.app-C59B43?style=for-the-badge&labelColor=181614&logo=vercel&logoColor=F7F5F0" alt="Live Demo" />
  </a>
  &nbsp;
  <a href="https://drive.google.com/file/d/1cKFdiFG4ARXTI-QmEt6-MHNfZxSqBXdj/view?usp=drive_link">
    <img src="https://img.shields.io/badge/Watch_Film-Full_Demo-181614?style=for-the-badge&labelColor=26211B&logo=googledrive&logoColor=E0BA63" alt="Watch Demo" />
  </a>
  &nbsp;
  <img src="https://img.shields.io/badge/.NET_8-Clean_Arch-181614?style=for-the-badge&labelColor=26211B&logo=dotnet&logoColor=E0BA63" alt=".NET 8" />
  &nbsp;
  <img src="https://img.shields.io/badge/React_19-Vite_8-181614?style=for-the-badge&labelColor=26211B&logo=react&logoColor=E0BA63" alt="React 19" />
  &nbsp;
  <img src="https://img.shields.io/badge/SQL_Server-EF_Core-181614?style=for-the-badge&labelColor=26211B&logo=microsoftsqlserver&logoColor=E0BA63" alt="SQL Server" />
</p>

<p>
  <sub>
    <a href="#experience">Experience</a> &nbsp;·&nbsp;
    <a href="#lifecycle">Lifecycle</a> &nbsp;·&nbsp;
    <a href="#portals">Three Portals</a> &nbsp;·&nbsp;
    <a href="#architecture">Architecture &amp; API</a> &nbsp;·&nbsp;
    <a href="#getting-started">Getting Started</a> &nbsp;·&nbsp;
    <a href="#deliverables">Deliverables</a>
  </sub>
</p>

</div>

> **EGHSELHA (إغسلها)** is a full-stack mobile car detailing platform built with **ASP.NET Core 8 (Clean Architecture)** and **React 19 + Vite**. Self-contained mobile vans travel directly to a customer's parked vehicle — handling live GPS dispatch, dynamic pricing, pre/post-wash **PhotoQA**, on-site **InspectionUpsell** approvals, and full admin oversight.

---

<a name="experience"></a>
<img src="./eghselha-ch-01.svg" alt="01 · The Experience & Demo" width="100%" />

| Landing &amp; Brand Experience | Treatment Menu &amp; Pricing |
| :---: | :---: |
| <img src="docs/screenshots/01-landing.jpg" alt="Landing Page" width="100%"/> | <img src="docs/screenshots/02-services.jpg" alt="Treatment Menu" width="100%"/> |

| Live GPS Van Tracking | Role-Based Onboarding |
| :---: | :---: |
| <img src="docs/screenshots/04-live-tracking.jpg" alt="Live GPS Tracking" width="100%"/> | <img src="docs/screenshots/03-register.jpg" alt="Create Account" width="100%"/> |

<div align="center">
  <sub><b>Pay After Inspection</b> — Card, in-app wallet, or cash</sub><br/><br/>
  <img src="docs/screenshots/05-payment.jpg" alt="Payment Flow" width="76%"/>
</div>

> [!TIP]
> A local copy of the demo film is included at [`EGSELHA_Fontend/public/eghselha-demo.mp4`](EGSELHA_Fontend/public/eghselha-demo.mp4).

---

<a name="lifecycle"></a>
<img src="./eghselha-ch-02.svg" alt="02 · Booking Lifecycle" width="100%" />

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

<a name="portals"></a>
<img src="./eghselha-ch-03.svg" alt="03 · Three Portals · One Ecosystem" width="100%" />

<table>
<tr>
<td width="33%" valign="top">

### 🧼 Customer Portal
- **Virtual Garage:** Save vehicles (`Sedan`, `SUV`, `Truck/Van`) & parking spots with gate notes.
- **Smart Booking:** Interactive **Leaflet** map, utility checks, & live price calculator.
- **Live Tracking:** Real-time status updates from `PENDING` to `COMPLETED`.
- **Trust & Control:** Approve/decline on-site upsells, review PhotoQA, and pay after inspection.

</td>
<td width="33%" valign="top">

### 🚐 Technician Portal
- **Availability & GPS:** Toggle online status and broadcast live coordinates.
- **Job Dispatch:** Accept/manage assigned bookings with full gate & vehicle notes.
- **Accountability:** Mandatory before & after **PhotoQA** uploads.
- **Earnings:** Track completed jobs, payouts, notifications, and profile settings.

</td>
<td width="33%" valign="top">

### 🛡️ Admin Portal
- **Operations Dashboard:** Real-time KPIs, booking pipeline, and revenue overview.
- **Catalog & Zones:** Manage service packages, add-ons, pricing, and coverage zones.
- **Verification:** Approve/manage technicians and customer accounts.
- **Resolution:** Handle disputes, refunds, and technician payouts.

</td>
</tr>
</table>

---

<a name="architecture"></a>
<img src="./eghselha-ch-04.svg" alt="04 · Architecture & API" width="100%" />

- **Clean Architecture & DDD:** 4-layer .NET 8 solution (`Domain`, `Application`, `Infrastructure`, `API`) with **22 Entities** and **14 Enums**.
- **Dual Authentication:** JWT Bearer tokens + **Google OAuth 2.0** with strict role-based routing (`Customer`, `Technician`, `Admin`).
- **Live GPS & Maps:** Real-time coordinate broadcasting & **Leaflet** map pinning.

| Controller | Base Route | Responsibility |
| :--- | :--- | :--- |
| `AuthController` | `/api/auth` | Registration, Login, Google OAuth, JWT issuance |
| `CustomersController` | `/api/customers` | Vehicles, Saved Addresses, Bookings, Upsell responses, Reviews |
| `TechniciansController` | `/api/technicians` | Availability/GPS, Job Offers, Wash Lifecycle, PhotoQA, Upsells, Earnings |
| `AdminsController` | `/api/admins` | Dashboard KPIs, Catalog/Zones, Technician Approval, Disputes, Payouts |
| `TestController` | `/api/test` | Health & connectivity checks |

<details>
<summary><b>📂 Repository Structure</b> (click to expand)</summary>
<br/>

```text
EGHSELHA/
├── WebCarWash/
│   ├── WebCarWash.Domain/          # 22 Entities & 14 Enums
│   ├── WebCarWash.Application/     # Business logic, DTOs & Interfaces
│   ├── WebCarWash.Infrastructure/  # Data, Migrations, Repositories, Security & Services
│   └── WebCarWash.API/             # Controllers (Auth, Customers, Technicians, Admins, Test)
├── EGSELHA_Fontend/
│   ├── public/                     # Static assets & demo media
│   └── src/                        # React 19 + Vite + Tailwind (customer, technician, admin)
├── database/                       # SQL Schema & ERD
├── docs/                           # PDFs, API docs & preview screenshots
├── presentation/                   # PPTX, PDF & website mockup
└── run-all.bat                     # Windows 1-click launcher
```

</details>

---

<a name="getting-started"></a>
<img src="./eghselha-ch-05.svg" alt="05 · Getting Started" width="100%" />

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) · [Node.js (v18+)](https://nodejs.org/) · [Microsoft SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)

### ⚡ 1-Click Launch (Windows)
```bash
run-all.bat
```
- **Frontend:** `http://localhost:5173` &nbsp;·&nbsp; **Backend Swagger:** `http://localhost:58300/swagger`

<details>
<summary><b>🛠 Manual Setup &amp; Environment Variables</b> (click to expand)</summary>
<br/>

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

- **Frontend (`.env`):** `VITE_API_ORIGIN=http://localhost:58300`, `VITE_GOOGLE_CLIENT_ID=...`
- **Backend (`appsettings.json`):** See `appsettings.Production.example.json` for `ConnectionStrings`, `Jwt`, `AdminSeed`, `Smtp`, and `Cors`.

</details>

> [!NOTE]
> The backend automatically seeds initial catalog data (packages, add-ons, service zones) and demo accounts on startup.

| Role | Email | Password |
| :--- | :--- | :--- |
| **Admin** | `admin@yourdomain.com` | *Configured in `AdminSeed`* |
| **Customer** | `customer@eghselha.test` | *Register via UI or `/api/auth`* |
| **Technician** | `tech@eghselha.test` | *Register & approve via Admin* |

---

<a name="deliverables"></a>
<img src="./eghselha-ch-06.svg" alt="06 · Deliverables & Team" width="100%" />

| Deliverable | Files |
| :--- | :--- |
| **Project Documentation (PDF)** | [docs/EGHSELHA_Project_Documentation.pdf](docs/EGHSELHA_Project_Documentation.pdf) |
| **API Documentation (PDF & MD)** | [docs/EGHSELHA_API_Documentation.pdf](docs/EGHSELHA_API_Documentation.pdf) · [docs/EGHSELHA_API_Documentation.md](docs/EGHSELHA_API_Documentation.md) |
| **Database Schema & ERD** | [database/Database_Schema.sql](database/Database_Schema.sql) · [database/Database_ERD.pdf](database/Database_ERD.pdf) |
| **Presentation (PPTX & PDF)** | [presentation/EGHSELHA_Presentation.pptx](presentation/EGHSELHA_Presentation.pptx) · [presentation/EGHSELHA_Presentation.pdf](presentation/EGHSELHA_Presentation.pdf) |
| **Website UI Mockup** | [presentation/EGHSELHA_Website_Mockup.jpg](presentation/EGHSELHA_Website_Mockup.jpg) |

### 👥 Contributors

<div align="center">

<a href="https://github.com/Abdallah-ElMala/EGHSELHA/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=Abdallah-ElMala/EGHSELHA" alt="Contributors" />
</a>

<br/><br/>

<img src="./eghselha-footer.svg" alt="EGHSELHA — A private studio on wheels" width="100%" />

<br/>

<a href="#top"><sub>↑ Back to Top</sub></a>

</div>
