# Student Management System

A complete ASP.NET Core MVC mini project for managing students, faculty, courses, enrollments, attendance, marks, and role-based academic reports.

## Technology

- .NET 10 / ASP.NET Core MVC
- C#
- Entity Framework Core 10.0.15
- ASP.NET Core Identity
- SQL Server LocalDB / Azure SQL
- Bootstrap 5, HTML5, CSS3, JavaScript

## Roles

- **Admin:** students, faculty, courses, enrollments, reports, users and roles
- **Faculty:** assigned courses, attendance, marks and academic reports
- **Student:** profile, courses, personal attendance and results

## Architecture

```text
Controllers -> ViewModels -> ApplicationDbContext -> SQL Server
                       |
                    Views
```

The project uses MVC separation, async EF Core operations, Identity authentication, server-side `[Authorize]` role checks, model validation, anti-forgery validation, and SQL constraints.

## Database Relationships

```mermaid
erDiagram
    ApplicationUser ||--o| Student : links
    ApplicationUser ||--o| Faculty : links
    Department ||--o{ Student : contains
    Department ||--o{ Faculty : contains
    Department ||--o{ Course : contains
    Faculty o{--o{ Course : teaches
    Student ||--o{ Enrollment : has
    Course ||--o{ Enrollment : has
    Enrollment ||--o{ Attendance : records
    Enrollment ||--o| Mark : records
```

Important constraints:

- Unique Student ID and Student Email
- Unique Faculty Employee ID and Faculty Email
- Unique Course Code
- Composite `(StudentId, CourseId)` enrollment key
- Composite `(StudentId, CourseId, AttendanceDate)` attendance key
- One Mark row per `(StudentId, CourseId)`
- Marks check: components are non-negative and cannot exceed MaximumMarks

## Application Workflow

```mermaid
flowchart LR
    A[Sign in or register] --> B{Identity role}
    B -->|Admin| C[Manage students and faculty]
    C --> D[Manage courses and enrollments]
    B -->|Faculty| E[Select assigned course]
    E --> F[Save attendance or marks]
    B -->|Student| G[View profile courses attendance results]
    D --> F
    F --> G
```

## Run Locally

1. Install .NET 10 SDK and SQL Server LocalDB.
2. Open the project in Visual Studio 2022 or VS Code.
3. Configure the Admin user secrets:

```powershell
dotnet user-secrets set "AdminUser:Email" "admin@college.local"
dotnet user-secrets set "AdminUser:Password" "Use-A-Strong-12Char!Password"
```

4. Restore, migrate, build and run:

```powershell
dotnet restore
dotnet ef database update
dotnet build
dotnet run
```

Open `http://localhost:5156`.

The development database is:

```text
Server=(localdb)\MSSQLLocalDB
Database=StudentManagementDb
```

## Test Accounts

- **Admin:** configure in User Secrets with `AdminUser:*`
- **Student:** use **Create an account** on the login page
- **Faculty:** create a faculty account from the Admin **Faculty** page

Do not commit passwords or production secrets.

## Main Features

- Dashboard statistics
- Student search, department/semester filters and pagination
- Student, faculty and course CRUD
- Department-based course enrollment
- Faculty-assigned course access
- Duplicate-safe attendance and marks
- Personal student attendance/results
- Attendance and marks reports
- UTF-8 CSV exports
- Responsive mobile navigation

## Project Structure

```text
StudentManagement/
  Controllers/
  Data/
  Models/
  ViewModels/
  Views/
  Services/
  Migrations/
  wwwroot/
  appsettings.json
  appsettings.Development.json
  appsettings.Production.json
  Dockerfile
```

## Database Commands

```powershell
dotnet ef migrations add <MigrationName>
dotnet ef database update
dotnet ef migrations list
dotnet ef database drop
```

## Screenshots

Add final screenshots here:

1. Login / registration
2. Admin dashboard
3. Student management
4. Course and enrollment management
5. Attendance entry
6. Marks entry and results
7. Mobile view

## Deployment

### Azure App Service + Azure SQL

1. Create an Azure SQL database and server.
2. In Azure App Service, set environment variables:

```text
ConnectionStrings__DefaultConnection=<secured Azure SQL connection string>
AdminUser__Email=<administrator email>
AdminUser__Password=<strong administrator password>
ASPNETCORE_ENVIRONMENT=Production
```

3. Publish:

```powershell
dotnet publish StudentManagement/StudentManagement.csproj -c Release -o publish
```

4. Deploy the `publish` directory to Azure App Service.
5. Restrict Azure SQL network access and allow the App Service.
6. Apply migrations from a trusted development shell:

```powershell
$env:ConnectionStrings__DefaultConnection="<Azure SQL connection string>"
dotnet ef database update --project StudentManagement/StudentManagement.csproj --configuration Release
```

### Alternative: Docker / Azure Container Apps

The included Dockerfile can be published to Azure Container Apps or any container platform:

```powershell
docker build -t student-management StudentManagement
docker run -p 8080:8080 `
  -e ASPNETCORE_ENVIRONMENT=Production `
  -e "ConnectionStrings__DefaultConnection=<SQL connection string>" `
  -e "AdminUser__Email=<admin email>" `
  -e "AdminUser__Password=<strong password>" `
  student-management
```

Open `http://localhost:8080`.

Do not publish until HTTPS and a public URL are configured. The public deployment URL must be tested before claiming the application is deployed.

## Future Enhancements

- Automated unit and integration tests
- PDF report exports
- Email notifications
- Student document uploads
- Password reset and email confirmation
- Department-level reporting charts
- CI/CD pipeline
