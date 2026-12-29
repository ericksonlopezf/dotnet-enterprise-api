# Quick Start: EnterpriseApi

> **Target Framework**: `.NET 10.0` (`net10.0`) | **Architecture**: Clean Architecture Vertical Slices

---

## 1. Prerequisites
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`10.0.100` pinned in `global.json`)
- PostgreSQL 17 instance (required only when running `src/EnterpriseApi.Api`; `samples/EricksonLopez.EnterpriseApi.Showcase` runs standalone in-memory)

---

## 2. Launching the Executable Showcase (Fastest Path)

```powershell
dotnet run --project samples/EricksonLopez.EnterpriseApi.Showcase -c Release -- --all
```

Or launch the live API host (requires `ConnectionStrings:DefaultConnection` and `Jwt:SecretKey` configured; `launchSettings.json` binds `https://localhost:7228` and `http://localhost:5286`, while `Dockerfile` exposes `http://localhost:8080`):

```powershell
dotnet run --project src/EnterpriseApi.Api -c Release --launch-profile https
```

---

## 3. Creating a Product (`POST /api/products`)

```bash
curl -X POST https://localhost:7228/api/products \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <JWT_TOKEN>" \
  -d '{
    "name": "Precision Sensor X1",
    "description": "Industrial IoT optical telemetry sensor",
    "price": 189.99,
    "initialStock": 100
  }'
```

### Expected Response (`201 Created`):
Returns the newly created `Guid` product identifier with the `Location` header pointing to `GetProductById`.

---

## 4. Querying Catalog Products (`GET /api/products`)

```bash
curl -X GET "https://localhost:7228/api/products?page=1&pageSize=10"
```

### Expected Response (`200 OK`):
```json
{
  "items": [
    {
      "id": "e3a89182-45e0-4786-90f7-b76bb08801ce",
      "name": "Precision Sensor X1",
      "description": "Industrial IoT optical telemetry sensor",
      "price": 189.99,
      "stockQuantity": 100,
      "isActive": true,
      "createdAt": "2026-08-19T12:00:00Z"
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 10,
  "totalPages": 1,
  "hasNextPage": false,
  "hasPreviousPage": false
}
```

---

## 5. Next Steps
- Review the [Architecture Guide](architecture.md) and [Functional Map](showcase/functional-map.md).
- Explore production recipes in the [Cookbook](cookbook.md).
- Consult the [API Reference](api-reference.md) and [Public API Inventory](showcase/api-inventory.md).
- Review the [CI/CD & Quality Gates](cicd.md) guide for automated workflows and Docker deployment.
