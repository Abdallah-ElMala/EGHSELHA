-- ============================================================================
-- EGHSELHA (إغسلها) — On-Demand Mobile Automotive Detailing Platform
-- SQL Server Database Schema Script (Code-First EF Core 8 Equivalent)
-- Total Entities: 21 Tables (Table-Per-Type Inheritance for Users)
-- ============================================================================

IF DB_ID(N'WebCarWashDb') IS NULL
BEGIN
    CREATE DATABASE [WebCarWashDb];
END
GO

USE [WebCarWashDb];
GO

-- ============================================================================
-- 1. CORE AUTHENTICATION & TPT USER HIERARCHY
-- ============================================================================

CREATE TABLE [dbo].[Users] (
    [Id]                      UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Users] PRIMARY KEY,
    [FullName]                NVARCHAR(150)    NOT NULL,
    [Phone]                   NVARCHAR(20)     NOT NULL,
    [Email]                   NVARCHAR(150)    NOT NULL,
    [PasswordHash]            NVARCHAR(500)    NOT NULL,
    [Role]                    NVARCHAR(30)     NOT NULL, -- Customer | Technician | Admin
    [IsPhoneVerified]         BIT              NOT NULL DEFAULT 0,
    [CreatedAt]               DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME(),
    [RefreshToken]            NVARCHAR(500)    NULL,
    [RefreshTokenExpiryTime]  DATETIME2        NULL,
    [IsEmailConfirmed]        BIT              NOT NULL DEFAULT 0,
    [EmailConfirmationToken]  NVARCHAR(500)    NULL,
    [EmailConfirmationExpiry] DATETIME2        NULL,
    [PasswordResetToken]      NVARCHAR(500)    NULL,
    [PasswordResetExpiry]     DATETIME2        NULL,
    [TwoFactorEnabled]        BIT              NOT NULL DEFAULT 0,
    [TwoFactorCode]           NVARCHAR(50)     NULL,
    [TwoFactorExpiry]         DATETIME2        NULL,
    [GoogleSubjectId]         NVARCHAR(150)    NULL
);
GO

CREATE UNIQUE INDEX [IX_Users_Email] ON [dbo].[Users] ([Email]);
CREATE INDEX [IX_Users_Phone] ON [dbo].[Users] ([Phone]);
GO

CREATE TABLE [dbo].[Admins] (
    [Id]          UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Admins] PRIMARY KEY,
    [Permissions] NVARCHAR(1000)   NOT NULL,
    [LastLogin]   DATETIME2        NULL,
    CONSTRAINT [FK_Admins_Users_Id] FOREIGN KEY ([Id]) REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[Customers] (
    [Id]             UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Customers] PRIMARY KEY,
    [WalletBalance]  REAL             NOT NULL DEFAULT 0,
    [LoyaltyPoints]  INT              NOT NULL DEFAULT 0,
    [SavedAddresses] NVARCHAR(MAX)    NOT NULL DEFAULT N'[]',
    [GateNotes]      NVARCHAR(500)    NULL,
    CONSTRAINT [FK_Customers_Users_Id] FOREIGN KEY ([Id]) REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[ServiceZones] (
    [Id]                    UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_ServiceZones] PRIMARY KEY,
    [ZoneName]              NVARCHAR(120)    NOT NULL,
    [PolygonBoundary]       NVARCHAR(MAX)    NOT NULL, -- JSON array of Lat/Lng points
    [Status]                NVARCHAR(30)     NOT NULL, -- ACTIVE | INACTIVE
    [BaseDistanceSurcharge] REAL             NOT NULL,
    [PeakSurgeMultiplier]   REAL             NOT NULL DEFAULT 1.0,
    [MaxTechnicians]        INT              NOT NULL,
    [AdminId]               UNIQUEIDENTIFIER NULL,
    CONSTRAINT [FK_ServiceZones_Admins_AdminId] FOREIGN KEY ([AdminId]) REFERENCES [dbo].[Admins]([Id]) ON DELETE SET NULL
);
GO

CREATE TABLE [dbo].[Technicians] (
    [Id]                        UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Technicians] PRIMARY KEY,
    [NationalId]                NVARCHAR(14)     NOT NULL,
    [IsOnline]                  BIT              NOT NULL DEFAULT 0,
    [CurrentLatitude]           REAL             NOT NULL DEFAULT 0,
    [CurrentLongitude]          REAL             NOT NULL DEFAULT 0,
    [Rating]                    REAL             NOT NULL DEFAULT 5.0,
    [AcceptanceRate]            REAL             NOT NULL DEFAULT 100.0,
    [TodayEarnings]             REAL             NOT NULL DEFAULT 0,
    [TotalBalance]              REAL             NOT NULL DEFAULT 0,
    [VanLevel]                  NVARCHAR(100)    NOT NULL,
    [VerifiedEquipment]         NVARCHAR(MAX)    NOT NULL DEFAULT N'[]',
    [ServiceArea]               NVARCHAR(MAX)    NOT NULL DEFAULT N'',
    [ShortBio]                  NVARCHAR(MAX)    NOT NULL DEFAULT N'',
    [WorkingDays]               NVARCHAR(MAX)    NOT NULL DEFAULT N'',
    [WorkingHours]              NVARCHAR(MAX)    NOT NULL DEFAULT N'',
    [PushNotificationsEnabled]  BIT              NOT NULL DEFAULT 1,
    [SmsNotificationsEnabled]   BIT              NOT NULL DEFAULT 0,
    [EmailNotificationsEnabled] BIT              NOT NULL DEFAULT 1,
    [AvatarUrl]                 NVARCHAR(MAX)    NULL,
    [ServiceZoneId]             UNIQUEIDENTIFIER NULL,
    [DateOfBirth]               DATETIME2        NULL,
    [VehicleType]               NVARCHAR(100)    NULL,
    [VehicleName]               NVARCHAR(150)    NULL,
    [VehiclePlate]              NVARCHAR(50)     NULL,
    CONSTRAINT [FK_Technicians_Users_Id] FOREIGN KEY ([Id]) REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Technicians_ServiceZones_ServiceZoneId] FOREIGN KEY ([ServiceZoneId]) REFERENCES [dbo].[ServiceZones]([Id]) ON DELETE SET NULL
);
GO

CREATE UNIQUE INDEX [IX_Technicians_NationalId] ON [dbo].[Technicians] ([NationalId]) WHERE [NationalId] IS NOT NULL;
CREATE INDEX [IX_Technicians_ServiceZoneId] ON [dbo].[Technicians] ([ServiceZoneId]);
GO

-- ============================================================================
-- 2. CATALOG, GARAGE & NOTIFICATIONS
-- ============================================================================

CREATE TABLE [dbo].[ServicePackages] (
    [Id]                     UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_ServicePackages] PRIMARY KEY,
    [Name]                   NVARCHAR(100)    NOT NULL,
    [BasePrice]              REAL             NOT NULL,
    [DurationMinutes]        INT              NOT NULL,
    [RequiresElectricity]    BIT              NOT NULL,
    [RequiresWater]          BIT              NOT NULL,
    [RequiresPrivateParking] BIT              NOT NULL,
    [RequiresCustomerReturn] BIT              NOT NULL,
    [IncludedServices]       NVARCHAR(MAX)    NOT NULL DEFAULT N'[]'
);
GO

CREATE TABLE [dbo].[AddOns] (
    [Id]          UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_AddOns] PRIMARY KEY,
    [Name]        NVARCHAR(100)    NOT NULL,
    [Price]       REAL             NOT NULL,
    [Description] NVARCHAR(500)    NOT NULL,
    [IsActive]    BIT              NOT NULL DEFAULT 1
);
GO

CREATE TABLE [dbo].[Vehicles] (
    [Id]             UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Vehicles] PRIMARY KEY,
    [CustomerId]     UNIQUEIDENTIFIER NOT NULL,
    [Make]           NVARCHAR(80)     NOT NULL,
    [Model]          NVARCHAR(80)     NOT NULL,
    [Year]           INT              NOT NULL,
    [Color]          NVARCHAR(50)     NOT NULL,
    [LicensePlate]   NVARCHAR(30)     NOT NULL,
    [SizeType]       NVARCHAR(30)     NOT NULL, -- SEDAN | SUV | TRUCK_VAN
    [SizeMultiplier] REAL             NOT NULL DEFAULT 1.0,
    [PhotoUrl]       NVARCHAR(500)    NULL,
    CONSTRAINT [FK_Vehicles_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[Notifications] (
    [Id]          UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Notifications] PRIMARY KEY,
    [UserId]      UNIQUEIDENTIFIER NOT NULL,
    [Title]       NVARCHAR(MAX)    NOT NULL,
    [Description] NVARCHAR(MAX)    NOT NULL,
    [CreatedAt]   DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME(),
    [Type]        NVARCHAR(MAX)    NOT NULL,
    [IsRead]      BIT              NOT NULL DEFAULT 0,
    CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
);
GO

-- ============================================================================
-- 3. CORE BOOKINGS & WORKFLOW TABLES
-- ============================================================================

CREATE TABLE [dbo].[Bookings] (
    [Id]                  UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Bookings] PRIMARY KEY,
    [BookingNumber]       NVARCHAR(50)     NOT NULL,
    [Status]              NVARCHAR(30)     NOT NULL, -- PENDING, DEPOSIT_PAID, DISPATCHED, ON_THE_WAY, ARRIVED, WASHING, COMPLETED, CANCELLED
    [BookingType]         NVARCHAR(40)     NOT NULL, -- FAST_TRACK, SCHEDULED, SUBSCRIPTION_WEEKLY, SUBSCRIPTION_MONTHLY
    [ScheduledAt]         DATETIME2        NOT NULL,
    [ParkingLatitude]     REAL             NOT NULL,
    [ParkingLongitude]    REAL             NOT NULL,
    [Address]             NVARCHAR(MAX)    NOT NULL,
    [DistanceText]        NVARCHAR(MAX)    NOT NULL,
    [ParkingType]         NVARCHAR(40)     NOT NULL,
    [HasElectricity]      BIT              NOT NULL,
    [HasWaterAccess]      BIT              NOT NULL,
    [BasePackagePrice]    REAL             NOT NULL,
    [VehicleMultiplier]   REAL             NOT NULL,
    [AddOnsSubtotal]      REAL             NOT NULL,
    [DistanceSurcharge]   REAL             NOT NULL,
    [PeakSurgeMultiplier] REAL             NOT NULL,
    [UpsellTotal]         REAL             NOT NULL,
    [TotalPrice]          REAL             NOT NULL,
    [DepositAmount]       REAL             NOT NULL DEFAULT 200,
    [RemainingBalance]    REAL             NOT NULL,
    [CustomerId]          UNIQUEIDENTIFIER NOT NULL,
    [TechnicianId]        UNIQUEIDENTIFIER NULL,
    [VehicleId]           UNIQUEIDENTIFIER NOT NULL,
    [ServicePackageId]    UNIQUEIDENTIFIER NOT NULL,
    [ServiceZoneId]       UNIQUEIDENTIFIER NOT NULL,
    [AcceptedAt]          DATETIME2        NULL,
    [OnTheWayAt]          DATETIME2        NULL,
    [ArrivedAt]           DATETIME2        NULL,
    [WashingStartedAt]    DATETIME2        NULL,
    [CompletedAt]         DATETIME2        NULL,
    [CancelledBy]         NVARCHAR(30)     NULL,
    CONSTRAINT [FK_Bookings_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Bookings_Technicians_TechnicianId] FOREIGN KEY ([TechnicianId]) REFERENCES [dbo].[Technicians]([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Bookings_Vehicles_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [dbo].[Vehicles]([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Bookings_ServicePackages_ServicePackageId] FOREIGN KEY ([ServicePackageId]) REFERENCES [dbo].[ServicePackages]([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Bookings_ServiceZones_ServiceZoneId] FOREIGN KEY ([ServiceZoneId]) REFERENCES [dbo].[ServiceZones]([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_Bookings_BookingNumber] ON [dbo].[Bookings] ([BookingNumber]);
GO

CREATE TABLE [dbo].[BookingAddOns] (
    [Id]             UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_BookingAddOns] PRIMARY KEY,
    [BookingId]      UNIQUEIDENTIFIER NOT NULL,
    [AddOnId]        UNIQUEIDENTIFIER NOT NULL,
    [PriceAtBooking] REAL             NOT NULL,
    CONSTRAINT [FK_BookingAddOns_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_BookingAddOns_AddOns_AddOnId] FOREIGN KEY ([AddOnId]) REFERENCES [dbo].[AddOns]([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [dbo].[JobOffers] (
    [Id]           UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_JobOffers] PRIMARY KEY,
    [BookingId]    UNIQUEIDENTIFIER NOT NULL,
    [TechnicianId] UNIQUEIDENTIFIER NOT NULL,
    [Status]       NVARCHAR(30)     NOT NULL, -- OFFERED, ACCEPTED, DECLINED, EXPIRED
    [PayoutAmount] REAL             NOT NULL,
    [OfferedAt]    DATETIME2        NOT NULL,
    [ExpiresAt]    DATETIME2        NOT NULL,
    CONSTRAINT [FK_JobOffers_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_JobOffers_Technicians_TechnicianId] FOREIGN KEY ([TechnicianId]) REFERENCES [dbo].[Technicians]([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [dbo].[PhotoQAs] (
    [Id]           UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_PhotoQAs] PRIMARY KEY,
    [BookingId]    UNIQUEIDENTIFIER NOT NULL,
    [PhotoType]    NVARCHAR(20)     NOT NULL, -- BEFORE | AFTER
    [Category]     NVARCHAR(30)     NOT NULL, -- FRONT, REAR, LEFT, RIGHT, INTERIOR, ROOF
    [ImageUrl]     NVARCHAR(500)    NOT NULL,
    [Timestamp]    DATETIME2        NOT NULL,
    [GpsLatitude]  REAL             NOT NULL,
    [GpsLongitude] REAL             NOT NULL,
    [IsVerified]   BIT              NOT NULL,
    CONSTRAINT [FK_PhotoQAs_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings]([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[InspectionUpsells] (
    [Id]                 UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_InspectionUpsells] PRIMARY KEY,
    [BookingId]          UNIQUEIDENTIFIER NOT NULL,
    [TechnicianNote]     NVARCHAR(1000)   NOT NULL,
    [EvidencePhotoUrl]   NVARCHAR(500)    NOT NULL,
    [AdditionalPrice]    REAL             NOT NULL,
    [Status]             NVARCHAR(30)     NOT NULL, -- PENDING, APPROVED, DECLINED
    [RequestedAt]        DATETIME2        NOT NULL,
    [RespondedAt]        DATETIME2        NULL,
    CONSTRAINT [FK_InspectionUpsells_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings]([Id]) ON DELETE CASCADE
);
GO
CREATE UNIQUE INDEX [IX_InspectionUpsells_BookingId] ON [dbo].[InspectionUpsells] ([BookingId]);
GO

-- ============================================================================
-- 4. FINANCIAL LEDGER, INVOICES, REVIEWS, DISPUTES & ONBOARDING
-- ============================================================================

CREATE TABLE [dbo].[Payments] (
    [Id]             UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Payments] PRIMARY KEY,
    [BookingId]      UNIQUEIDENTIFIER NOT NULL,
    [Amount]         REAL             NOT NULL,
    [PaymentType]    NVARCHAR(30)     NOT NULL, -- DEPOSIT | FINAL | UPSELL
    [PaymentMethod]  NVARCHAR(30)     NOT NULL, -- CARD | WALLET | VODAFONE_CASH | INSTAPAY | CASH
    [Status]         NVARCHAR(30)     NOT NULL,
    [TransactionRef] NVARCHAR(150)    NOT NULL,
    [PaidAt]         DATETIME2        NULL,
    CONSTRAINT [FK_Payments_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings]([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[Invoices] (
    [Id]            UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Invoices] PRIMARY KEY,
    [InvoiceNumber] NVARCHAR(50)     NOT NULL,
    [BookingId]     UNIQUEIDENTIFIER NOT NULL,
    [Subtotal]      REAL             NOT NULL,
    [AddOnsTotal]   REAL             NOT NULL,
    [DistanceFee]   REAL             NOT NULL,
    [DepositPaid]   REAL             NOT NULL,
    [FinalPaid]     REAL             NOT NULL,
    [TotalAmount]   REAL             NOT NULL,
    [VatAmount]     REAL             NOT NULL,
    [IssuedAt]      DATETIME2        NOT NULL,
    CONSTRAINT [FK_Invoices_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings]([Id]) ON DELETE CASCADE
);
GO
CREATE UNIQUE INDEX [IX_Invoices_BookingId] ON [dbo].[Invoices] ([BookingId]);
CREATE UNIQUE INDEX [IX_Invoices_InvoiceNumber] ON [dbo].[Invoices] ([InvoiceNumber]);
GO

CREATE TABLE [dbo].[Payouts] (
    [Id]             UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Payouts] PRIMARY KEY,
    [TechnicianId]   UNIQUEIDENTIFIER NOT NULL,
    [Amount]         REAL             NOT NULL,
    [PayoutMethod]   NVARCHAR(50)     NOT NULL, -- Instapay | Vodafone Cash | Bank Transfer
    [AccountDetails] NVARCHAR(250)    NOT NULL,
    [Status]         NVARCHAR(30)     NOT NULL, -- PENDING, APPROVED, REJECTED
    [RequestedAt]    DATETIME2        NOT NULL,
    [ProcessedAt]    DATETIME2        NULL,
    CONSTRAINT [FK_Payouts_Technicians_TechnicianId] FOREIGN KEY ([TechnicianId]) REFERENCES [dbo].[Technicians]([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [dbo].[Reviews] (
    [Id]                    UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Reviews] PRIMARY KEY,
    [BookingId]             UNIQUEIDENTIFIER NOT NULL,
    [CustomerId]            UNIQUEIDENTIFIER NOT NULL,
    [PunctualityRating]     INT              NOT NULL,
    [CleanlinessRating]     INT              NOT NULL,
    [ProfessionalismRating] INT              NOT NULL,
    [AverageRating]         REAL             NOT NULL,
    [SelectedTags]          NVARCHAR(MAX)    NOT NULL,
    [TipAmount]             REAL             NOT NULL,
    [CommentText]           NVARCHAR(1000)   NULL,
    CONSTRAINT [FK_Reviews_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Reviews_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([Id]) ON DELETE NO ACTION
);
GO
CREATE UNIQUE INDEX [IX_Reviews_BookingId] ON [dbo].[Reviews] ([BookingId]);
GO

CREATE TABLE [dbo].[Disputes] (
    [Id]           UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_Disputes] PRIMARY KEY,
    [BookingId]    UNIQUEIDENTIFIER NOT NULL,
    [CustomerId]   UNIQUEIDENTIFIER NOT NULL,
    [AdminId]      UNIQUEIDENTIFIER NULL,
    [Reason]       NVARCHAR(1000)   NOT NULL,
    [Status]       NVARCHAR(30)     NOT NULL, -- OPEN, RESOLVED, REFUNDED
    [EvidenceUrls] NVARCHAR(MAX)    NOT NULL,
    [AdminNotes]   NVARCHAR(1000)   NULL,
    [FiledAt]      DATETIME2        NOT NULL,
    [ResolvedAt]   DATETIME2        NULL,
    CONSTRAINT [FK_Disputes_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[Bookings]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Disputes_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Disputes_Admins_AdminId] FOREIGN KEY ([AdminId]) REFERENCES [dbo].[Admins]([Id]) ON DELETE SET NULL
);
GO
CREATE UNIQUE INDEX [IX_Disputes_BookingId] ON [dbo].[Disputes] ([BookingId]);
GO

CREATE TABLE [dbo].[TechnicianApplications] (
    [Id]                    UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_TechnicianApplications] PRIMARY KEY,
    [TechnicianId]          UNIQUEIDENTIFIER NOT NULL,
    [AdminId]               UNIQUEIDENTIFIER NULL,
    [Status]                NVARCHAR(50)     NOT NULL, -- PENDING, APPROVED, REJECTED
    [HasPressureWasher]     BIT              NOT NULL,
    [HasVacuumExtractor]    BIT              NOT NULL,
    [HasWaterTankGenerator] BIT              NOT NULL,
    [HasVehicle]            BIT              NOT NULL,
    [SubmittedAt]           DATETIME2        NOT NULL,
    CONSTRAINT [FK_TechnicianApplications_Technicians_TechnicianId] FOREIGN KEY ([TechnicianId]) REFERENCES [dbo].[Technicians]([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TechnicianApplications_Admins_AdminId] FOREIGN KEY ([AdminId]) REFERENCES [dbo].[Admins]([Id]) ON DELETE SET NULL
);
GO
CREATE UNIQUE INDEX [IX_TechnicianApplications_TechnicianId] ON [dbo].[TechnicianApplications] ([TechnicianId]);
GO

CREATE TABLE [dbo].[TechnicianDocuments] (
    [Id]            UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_TechnicianDocuments] PRIMARY KEY,
    [ApplicationId] UNIQUEIDENTIFIER NOT NULL,
    [DocumentType]  NVARCHAR(80)     NOT NULL,
    [FileUrl]       NVARCHAR(500)    NOT NULL,
    [IsVerified]    BIT              NOT NULL,
    CONSTRAINT [FK_TechnicianDocuments_TechnicianApplications_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [dbo].[TechnicianApplications]([Id]) ON DELETE CASCADE
);
GO

-- Note: Seed data (4 ServicePackages, 4 AddOns, 13 Cairo ServiceZones, and Admin accounts)
-- are automatically populated on startup via WebCarWash.Infrastructure.Data.DbInitializer.
