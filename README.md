<a name="top"></a>
<div align="center">
<img src="./assets/eghselha-hero.svg" alt="EGHSELHA — Mobile Automotive Atelier" width="100%"><img src="./assets/eghselha-story.svg" alt="EGHSELHA — Value Pillars & Domain Metrics" width="100%"><img src="./assets/eghselha-lifecycle.svg" alt="EGHSELHA — Animated Booking Lifecycle" width="100%"><img src="./assets/eghselha-portals.svg" alt="EGHSELHA — Three Portals: Customer, Technician, Admin" width="100%"><img src="./assets/eghselha-arch.svg" alt="EGHSELHA — 4-Layer Clean Architecture" width="100%"><img src="./assets/eghselha-footer.svg" alt="EGHSELHA — A private studio on wheels" width="100%">
<br/>
<p><sub><a href="https://eghselha.vercel.app/"><b>🌐 Live Demo (eghselha.vercel.app)</b></a> &nbsp;·&nbsp; <a href="https://drive.google.com/file/d/1cKFdiFG4ARXTI-QmEt6-MHNfZxSqBXdj/view?usp=drive_link"><b>🎬 Watch Full Film</b></a> &nbsp;·&nbsp; <a href="EGSELHA_Fontend/public/eghselha-demo.mp4"><b>Local Video</b></a></sub></p>
</div>

---

<div align="center">
<sub>✦ &nbsp; P R O D U C T &nbsp; G A L L E R Y &nbsp; ✦</sub>
<br/><br/>
<img src="docs/screenshots/01-landing.jpg" alt="Landing Page" width="49%" />
<img src="docs/screenshots/02-services.jpg" alt="Treatment Menu" width="49%" />
<img src="docs/screenshots/04-live-tracking.jpg" alt="Live GPS Tracking" width="49%" />
<img src="docs/screenshots/03-register.jpg" alt="Role-Based Onboarding" width="49%" />
<img src="docs/screenshots/05-payment.jpg" alt="Pay After Inspection" width="76%" />
</div>

<br/>

<details>
<summary><sub><b>✦ &nbsp; G E T T I N G &nbsp; S T A R T E D &nbsp; ( 1 - C L I C K &nbsp; &amp; &nbsp; M A N U A L )</b></sub></summary>
<br/>

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) · [Node.js (v18+)](https://nodejs.org/) · [Microsoft SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)

### ⚡ 1-Click Launch (Windows)
```bash
run-all.bat
```
- **Frontend:** `http://localhost:5173` &nbsp;·&nbsp; **Backend Swagger:** `http://localhost:58300/swagger`

### Manual Setup
```bash
# Backend
cd WebCarWash/WebCarWash.API
dotnet restore
dotnet ef database update --project ../WebCarWash.Infrastructure
dotnet run

# Frontend
cd EGSELHA_Fontend
npm install
cp .env.example .env
npm run dev
```

- **Demo Accounts:** `admin@yourdomain.com` (in `AdminSeed`), `customer@eghselha.test`, `tech@eghselha.test`

</details>

<details>
<summary><sub><b>✦ &nbsp; A P I &nbsp; R O U T E S &nbsp; &amp; &nbsp; R E P O S I T O R Y &nbsp; S T R U C T U R E</b></sub></summary>
<br/>

| Controller | Base Route | Responsibility |
| :--- | :--- | :--- |
| `AuthController` | `/api/auth` | Registration, Login, Google OAuth, JWT issuance |
| `CustomersController` | `/api/customers` | Vehicles, Saved Addresses, Bookings, Upsell responses, Reviews |
| `TechniciansController` | `/api/technicians` | Availability/GPS, Job Offers, Wash Lifecycle, PhotoQA, Upsells, Earnings |
| `AdminsController` | `/api/admins` | Dashboard KPIs, Catalog/Zones, Technician Approval, Disputes, Payouts |
| `TestController` | `/api/test` | Health & connectivity checks |

```text
EGHSELHA/
├── WebCarWash/         # Domain (22 Entities, 14 Enums), Application, Infrastructure, API
├── EGSELHA_Fontend/    # React 19 + Vite + Tailwind (customer, technician, admin)
├── database/           # SQL Schema & ERD
├── docs/               # PDFs, API docs & preview screenshots
├── presentation/       # PPTX, PDF & website mockup
└── run-all.bat         # Windows 1-click launcher
```

</details>

<details>
<summary><sub><b>✦ &nbsp; D O C U M E N T A T I O N &nbsp; &amp; &nbsp; D E L I V E R A B L E S</b></sub></summary>
<br/>

| Deliverable | Files |
| :--- | :--- |
| **Project Documentation (PDF)** | [docs/EGHSELHA_Project_Documentation.pdf](docs/EGHSELHA_Project_Documentation.pdf) |
| **API Documentation (PDF & MD)** | [docs/EGHSELHA_API_Documentation.pdf](docs/EGHSELHA_API_Documentation.pdf) · [docs/EGHSELHA_API_Documentation.md](docs/EGHSELHA_API_Documentation.md) |
| **Database Schema & ERD** | [database/Database_Schema.sql](database/Database_Schema.sql) · [database/Database_ERD.pdf](database/Database_ERD.pdf) |
| **Presentation (PPTX & PDF)** | [presentation/EGHSELHA_Presentation.pptx](presentation/EGHSELHA_Presentation.pptx) · [presentation/EGHSELHA_Presentation.pdf](presentation/EGHSELHA_Presentation.pdf) |
| **Website UI Mockup** | [presentation/EGHSELHA_Website_Mockup.jpg](presentation/EGHSELHA_Website_Mockup.jpg) |

</details>

<br/>

<div align="center">
  <sub><b>Contributors</b></sub><br/><br/>
  <a href="https://github.com/Abdallah-ElMala/EGHSELHA/graphs/contributors">
    <img src="https://contrib.rocks/image?repo=Abdallah-ElMala/EGHSELHA" alt="Contributors" />
  </a>
  <br/><br/>
  <a href="#top"><sub>↑ Back to Top</sub></a>
</div>
