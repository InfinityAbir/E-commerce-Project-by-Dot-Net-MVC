# Maa Mamata Variety Store 🛍️

An ASP.NET MVC-based e-commerce web application for managing a variety store.  
The system supports customer shopping features, profile management, and admin controls for product and order management.

---
[![Live Demo](https://img.shields.io/badge/Live_Demo-Visit_Site-2ea44f?style=for-the-badge&logo=googlechrome&logoColor=white)](http://maamamatavarietystore.runasp.net/)
---

## ✨ Features

- **User Features**
  - Browse products by category
  - Add products to cart
  - Manage cart (increase, decrease, remove, clear items)
  - Checkout and place orders
  - Can tracks orders
  - View profile information
  - Edit profile details
  - Change password securely
  - Reset forgotten password via email
  - Can give feedback on purchase

- **Admin Features**
  - Role-based authentication (Admin / Customer)
  - Admin dashboard with quick insights
  - Manage products (create, edit, delete, upload images)
  - View and manage orders
  - Inventory management
  - View and manage customers feedback

- **General**
  - Responsive UI with Bootstrap 5
  - Modern, clean design
  - SQL Server database integration
  - Email service for password reset

---

## 📸 Screenshots

### Homepage
![Homepage Screenshot](images/homepage.png)

### Product Page
![Product Screenshot](images/product.png)

### Admin Dashboard Page
![Dashboard Screenshot](images/dashboard.png)

### Profile Page
![Profile Screenshot](images/profile.png)

### Feedback Page
![Feedback Screenshot](images/feedback.png)

---

## 🛠️ Tech Stack

- **Framework:** ASP.NET MVC (.NET 9 / .NET Core MVC compatible)  
- **Frontend:** HTML5, CSS3, Bootstrap 5, JavaScript  
- **Backend:** C# (ASP.NET MVC)  
- **Database:** SQL Server (Entity Framework Code First)  
- **Authentication:** Identity & Session-based authentication  
- **Email Integration:** SMTP for password reset  
- **Version Control:** Git & GitHub  

---

## 🚀 Getting Started

### Prerequisites
- Visual Studio 2022 (or later)
- .NET SDK (9.0 or latest)
- SQL Server / LocalDB

### Setup
1. Clone this repository  
   ```bash
   git clone https://github.com/InfinityAbir/Maa-Mamata-Variety-Store.git
2. Open the solution in Visual Studio
3. Update the connection string in appsettings.json (if not use database backup file)
4. Configure SMTP settings for email in appsettings.json
5. Run the database migrations:
   ```bash
   Update-Database
6. Build and run the project (Ctrl + F5)
---
### 🔑 Default Accounts
Admin Account (auto-created if no admin exists)
Email: admin@yourapp.com
Password: 123456 ⚠️ (default plain password, can be hashed later)
---
Some users may experience a problem when trying to upload images in the product creation page through Visual Studio. The file dialog may close unexpectedly or the IDE may stop.

### Solution:
Run the project using the command line instead of Visual Studio.
### Setup
1. Go to the project directory (example: C:\Users\Lenovo\Desktop\Project\E-Commerce-website-main)
2. Open command prompt & run:
   ```bash
   dotnet run
3. Now Open the link & create product.
---
## 👨‍💻 Author
Developed by **Abir Hasan**  
© 2025 All Rights Reserved  

---
⭐ If you like this project, feel free to fork, star, or suggest improvements!
