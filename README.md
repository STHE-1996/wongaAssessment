## 📋 Table of Contents

- [Architecture Overview](#architecture-overview)
- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Getting Started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [Running with Docker (Recommended)](#running-with-docker-recommended)
  - [Running Locally (Development)](#running-locally-development)
- [API Endpoints](#api-endpoints)
- [Authentication](#authentication)
- [Environment Variables](#environment-variables)
- [Running Tests](#running-tests)
- [Build Script](#build-script)
- [Database Schema](#database-schema)
- [Microservice Architecture](#microservice-architecture)


### Prerequisites

Ensure you have the following installed:

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (v24+)
- [Docker Compose](https://docs.docker.com/compose/) (included with Docker Desktop)
- _(Optional for local dev)_ [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Running with Docker (Recommended)

**1. Clone the repository**
```bash
git clone https://github.com/STHE-1996/wonga-backend.git
cd WongaWebApi
```


**3. Start all services**
```bash
docker compose up --build
```

**4. Verify services are running**
```bash
docker compose ps
```

The API will be available at:

| Service       | URL                          |
|---------------|------------------------------|
| API Gateway   | http://localhost:5000         |
| Swagger UI    | http://localhost:5000/swagger |
| PostgreSQL    | localhost:5432                |

**5. Stop all services**
```bash
docker compose down
```

To also remove volumes (database data):
```bash
docker compose down -v
```

### Running Locally (Development)

**1. Start only the database**
```bash
docker compose up postgres -d
```


## 📡 API Endpoints

All endpoints are exposed through the API Gateway at `http://localhost:5000`.

### Auth Endpoints

#### `POST /api/auth/register`
Register a new user.

**Request body:**
```json
{
  "firstName": "Sthe",
  "lastName": "Buthelezi",
  "email": "sthie@gmail.com",
  "password": "123456"
}

```

**Response `201 Created`:**
```json
{
  "firstName": "Sthe",
  "lastName": "Buthelezi",
  "email": "sthie@gmail.com"
}
```

---

#### `POST /api/auth/login`
Log in and receive a JWT token.

**Request body:**
```json
{
  {
  "email": "sthe@gmail.com",
  "password": "123456"
}
}
```

**Response `200 OK`:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
}

```
### User Endpoints

> ⚠️ **Requires Authorization header**

#### `GET /api/users/me`
Retrieve the currently authenticated user's details.

**Headers:**
```
Authorization: Bearer <your_jwt_token>
```

**Response `200 OK`:**
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "username": "johndoe",
  "email": "john@example.com"
}
```

---

#### `GET /api/users/{id}`
Retrieve a specific user by ID. _(Requires authentication)_

**Headers:**
```
Authorization: Bearer <token>
```

**Response `200 OK`:**
```json
{
  "email": "sthe@gmail.com",
  "password": "123456"
}
```

### Error Responses

| Status | Meaning                              |
|--------|--------------------------------------|
| `400`  | Validation error / bad request       |
| `401`  | Missing or invalid JWT token         |
| `404`  | User not found                       |
| `409`  | Email already registered             |
| `500`  | Internal server error                |

---

## 🔐 Authentication

This API uses **JWT Bearer Tokens**.

**Flow:**
1. Call `POST /api/auth/register` to create an account.
2. Call `POST /api/auth/login` to receive a JWT token.
3. Include the token in the `Authorization` header for protected routes:
   ```
   Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
   ```

Tokens expire after the duration set in `JWT_EXPIRY_MINUTES` (default: 60 minutes).
