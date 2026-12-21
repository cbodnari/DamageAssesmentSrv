# DamageAssessmentSrv

## Overview
DamageAssessmentSrv is an ASP.NET Core Web API for
processing insurance damage assessment requests.

## Technology Stack
- .NET 10 / ASP.NET Core
- Entity Framework Core
- PostgreSQL
- Docker

## Current Development Status
The initial project structure has been created.

The project currently contains:
- Domain models
- Assessment request contract
- Assessment requests controller
- Entity Framework Core DbContext
- Reference data service
- API key and request validators
- Dockerfile
- The Solution contains currently the API Key as hardcoded values in the AppDbContext
- The values will be moved later in a configuration file.

## Database Migrations
The database schema is intended to be managed through
versioned Entity Framework Core migrations rather than
manual SQL schema creation.

Migration execution and multi-instance startup
coordination will be documented when implemented.

