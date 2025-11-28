# Stay Here Properties - Web Application

## Project Overview

Stay Here Properties is a web-based platform for managing rental properties. It streamlines tenant communications, lease management, maintenance tracking, and financial reporting.

**Project Status:** Fully functional and tested.

## Prerequisites

* .NET 8.0 SDK or later
* Visual Studio 2022 or VS Code
* Firebase account with Firestore and Authentication enabled
* Git for version control

## Installation & Setup

1. **Clone the repository**

```bash
git clone https://github.com/VCSTDN2024/insy7315-poe-tech-team
cd insy7315-poe-tech-team
```

2. **Restore dependencies**

```bash
dotnet restore
```

3. **Configure Firebase**

* Create a Firebase project
* Enable Email/Password authentication
* Create a Firestore database
* Set Firebase configuration in `appsettings.json`

4. **Run the application**

```bash
dotnet run
```

Access the app at `https://localhost:7000`.

## Team & Modules

* **Sandeep**: Admin Module – User and role management
* **Zahra**: Chatbot & Communication Module – Messaging and announcements
* **Kelechi**: Home & Reports Module – Dashboard and reporting
* **Makoma**: Leases Module – Lease agreements and payments
* **Choki**: Maintenance & Properties Module – Property and task management

## User Roles

* Administrators: Full access
* Property Managers: Portfolio management
* Caretakers: Task execution
* Tenants: Self-service portal
* Prospective Tenants: Property browsing

## Core Features

* **Property Management**: Add/edit properties, manage units, track occupancy
* **Lease Administration**: Manage leases, payments, and renewals
* **Maintenance System**: Track tickets, assign tasks, upload progress
* **Communication Hub**: Messaging and AI-powered chatbot
* **Reporting & Analytics**: Financial, occupancy, and maintenance reports

## Database Structure

* **Users**: Accounts and authentication
* **Properties & Units**: Listings and individual units
* **Leases & Payments**: Rental agreements and history
* **Maintenance**: Tickets and tasks
* **Communication**: Chats and announcements
* **Reports**: Generated system reports

## Development Standards

* Use Entity Framework Core with async operations
* Validate data and enforce role-based authorization
* Maintain consistent frontend styles

## Testing

* App tested with real Firebase data
* No seeded data used

## Deployment

* Publish for production:

```bash
dotnet publish -c Release -o ./publish
```

* Configure environment variables for Firebase and production database
* Set up SSL and email services for notifications

## Documentation

All project documents are stored in the `Documents` folder:

* [How-To Guide for Property Managers](Documents/How-To Guide for Property Managers Stay Here Properties Web App.pdf)
* [Technical Implementation Plan](Documents/Stay Here Properties - Web App Technical Implementation Plan.pdf)
* [Business Plan & Reflection](Documents/INSY7315 - Stay Here Properties - Business Plan & Reflection.pdf)

## Demo Video

* Demo Video: [https://youtu.be/84mhobn8dUA?si=H9F8o2QMz9mZ_FUW](https://youtu.be/84mhobn8dUA?si=H9F8o2QMz9mZ_FUW)

*Last Updated: 21 November 2025*
*Version: 1.0*
