# JomRePOS

Point-of-sale and inventory system built with C# WinForms (.NET Framework 4.8)
and SQL Server. Layered design: Domain, Data, Services, WinForms.

## Features
- Login with roles (Admin, Manager, Cashier) and salted SHA-256 passwords
- Product and inventory management
- Checkout with tax, discount, payment methods and receipt printing
- Sales analytics with CSV export
- User and role administration

## Requirements
- Windows 10/11, Visual Studio with the .NET desktop workload
- .NET Framework 4.8
- SQL Server Express and SSMS

## Setup
1. Run `Database/02_Rendon_Professor.sql` in SSMS. It creates the `rendon` database.
2. Check the connection string in `JomRePOS.WinForms/App.config` (default: `.\SQLEXPRESS`).
3. Open `JomRePOS.sln`, set **JomRePOS.WinForms** as the startup project, press F5.

## Demo accounts (change before any real use)
| Username | Password | Role |
|----------|----------|------|
| admin | Admin@123 | Admin |
| manager | Manager@123 | Manager |
| cashier | Cashier@123 | Cashier |

## Build the .exe
Switch to Release, Rebuild Solution, then copy the whole
`JomRePOS.WinForms/bin/Release` folder.

Author: Jomar Steve L. Rendon
