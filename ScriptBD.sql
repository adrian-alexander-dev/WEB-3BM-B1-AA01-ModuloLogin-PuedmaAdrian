-- =============================================
-- Script de base de datos - Taller Automotriz (AA01)
-- Tablas de ASP.NET Core Identity + roles iniciales
-- =============================================

IF DB_ID('TallerAutenticacionAA01') IS NULL
    CREATE DATABASE TallerAutenticacionAA01;
GO

USE TallerAutenticacionAA01;
GO

-- Usuarios (Nombre y Habilitado son campos propios del proyecto)
CREATE TABLE AspNetUsers (
    Id                   NVARCHAR(450) NOT NULL PRIMARY KEY,
    Nombre               NVARCHAR(MAX) NOT NULL,
    Habilitado           BIT NOT NULL,
    UserName             NVARCHAR(256) NULL,
    NormalizedUserName   NVARCHAR(256) NULL,
    Email                NVARCHAR(256) NULL,
    NormalizedEmail      NVARCHAR(256) NULL,
    EmailConfirmed       BIT NOT NULL,
    PasswordHash         NVARCHAR(MAX) NULL,   -- hash PBKDF2, nunca la contraseña real
    SecurityStamp        NVARCHAR(MAX) NULL,
    ConcurrencyStamp     NVARCHAR(MAX) NULL,
    PhoneNumber          NVARCHAR(MAX) NULL,
    PhoneNumberConfirmed BIT NOT NULL,
    TwoFactorEnabled     BIT NOT NULL,
    LockoutEnd           DATETIMEOFFSET NULL,  -- hasta cuando esta bloqueado
    LockoutEnabled       BIT NOT NULL,
    AccessFailedCount    INT NOT NULL          -- intentos fallidos
);

-- Roles (Cliente y Administrador)
CREATE TABLE AspNetRoles (
    Id               NVARCHAR(450) NOT NULL PRIMARY KEY,
    Name             NVARCHAR(256) NULL,
    NormalizedName   NVARCHAR(256) NULL,
    ConcurrencyStamp NVARCHAR(MAX) NULL
);

-- Relacion usuario - rol
CREATE TABLE AspNetUserRoles (
    UserId NVARCHAR(450) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    RoleId NVARCHAR(450) NOT NULL REFERENCES AspNetRoles(Id) ON DELETE CASCADE,
    PRIMARY KEY (UserId, RoleId)
);

-- Tablas que Identity necesita aunque este proyecto casi no las usa
CREATE TABLE AspNetUserClaims (
    Id         INT IDENTITY PRIMARY KEY,
    UserId     NVARCHAR(450) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    ClaimType  NVARCHAR(MAX) NULL,
    ClaimValue NVARCHAR(MAX) NULL
);

CREATE TABLE AspNetRoleClaims (
    Id         INT IDENTITY PRIMARY KEY,
    RoleId     NVARCHAR(450) NOT NULL REFERENCES AspNetRoles(Id) ON DELETE CASCADE,
    ClaimType  NVARCHAR(MAX) NULL,
    ClaimValue NVARCHAR(MAX) NULL
);

CREATE TABLE AspNetUserLogins (
    LoginProvider       NVARCHAR(450) NOT NULL,
    ProviderKey         NVARCHAR(450) NOT NULL,
    ProviderDisplayName NVARCHAR(MAX) NULL,
    UserId              NVARCHAR(450) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    PRIMARY KEY (LoginProvider, ProviderKey)
);

CREATE TABLE AspNetUserTokens (
    UserId        NVARCHAR(450) NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    LoginProvider NVARCHAR(450) NOT NULL,
    Name          NVARCHAR(450) NOT NULL,
    Value         NVARCHAR(MAX) NULL,
    PRIMARY KEY (UserId, LoginProvider, Name)
);
GO

-- Indices: correo y usuario unicos, busqueda por correo
CREATE UNIQUE INDEX UserNameIndex ON AspNetUsers(NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;
CREATE INDEX EmailIndex ON AspNetUsers(NormalizedEmail);
CREATE UNIQUE INDEX RoleNameIndex ON AspNetRoles(NormalizedName) WHERE NormalizedName IS NOT NULL;
GO

-- Roles iniciales
INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp) VALUES
    (NEWID(), 'Cliente', 'CLIENTE', NEWID()),
    (NEWID(), 'Administrador', 'ADMINISTRADOR', NEWID());
GO

-- Para que Entity Framework sepa que la migracion ya esta aplicada y no intente crear las tablas otra vez
CREATE TABLE __EFMigrationsHistory (
    MigrationId    NVARCHAR(150) NOT NULL PRIMARY KEY,
    ProductVersion NVARCHAR(32) NOT NULL
);
INSERT INTO __EFMigrationsHistory VALUES ('20261126234459_Inicial', '10.0.15');
GO

-- El usuario administrador NO se crea aqui porque su contraseña debe guardarse como hash.
-- Lo crea la aplicacion al iniciar (DbSeeder) usando Admin:Email y Admin:Password de User Secrets.
