# Restaurant Reservation System

<br>

## 📖 Description
**Restaurant Reservation System** is a Windows desktop application designed to simplify the management of restaurant reservations, tables, and daily guest arrivals.

The application allows restaurant staff to organize bookings, assign tables, and track reservation statuses in one place. Configurable customer and table fields allow the system to be adapted to the needs of different restaurants.

---

<br>

## 📄 Documentation

Full documentation is available here:  
[View Documentation](https://krzysztof-szczepanik.github.io/restaurant-reservation-system/)

---

<br>

## ✨ Features
- Creation, editing, and deletion of reservations
- Daily overview of reservations with status tracking
- Reservation search and filtering by date, time, guests, zones, and tables
- Assignment of multiple tables to a single reservation
- Table availability checking and seating capacity warnings
- Management of tables, seating capacity, and restaurant zones
- Configurable customer and table fields
- Local data storage without an external database server

---

<br>

## 🖥️ Preview

The following screenshots showcase the application's main views, reservation management tools, and configuration options.

<br>

<table>
    <tr>
        <td align="center" colspan="2"><strong>Today</strong></td>
    </tr>
    <tr>
        <td colspan="2"><img src="docs/assets/preview/today.png" alt="Daily reservation overview" width="100%" /></td>
    </tr>
    <tr>
        <td align="center" width="50%"><strong>Reservations</strong></td>
        <td align="center" width="50%"><strong>Tables</strong></td>
    </tr>
    <tr>
        <td><img src="docs/assets/preview/reservations.png" alt="Reservation management" width="100%" /></td>
        <td><img src="docs/assets/preview/tables.png" alt="Table management" width="100%" /></td>
    </tr>
    <tr>
        <td align="center"><strong>Add Reservation</strong></td>
        <td align="center"><strong>Select Tables</strong></td>
    </tr>
    <tr>
        <td><img src="docs/assets/preview/add-reservation.png" alt="Add reservation form" width="100%" /></td>
        <td><img src="docs/assets/preview/select-tables.png" alt="Table selection and availability" width="100%" /></td>
    </tr>
    <tr>
        <td align="center"><strong>Filter Reservations</strong></td>
        <td align="center"><strong>Initial Setup</strong></td>
    </tr>
    <tr>
        <td><img src="docs/assets/preview/filter-reservations.png" alt="Reservation filtering" width="100%" /></td>
        <td><img src="docs/assets/preview/initial-setup.png" alt="Initial application configuration" width="100%" /></td>
    </tr>
</table>

---

<br>

## 🚀 Getting Started

### Download

Download the latest version of **Restaurant Reservation System** from the [GitHub Releases](https://github.com/krzysztof-szczepanik/restaurant-reservation-system/releases/latest) page.

The application is available as a self-contained, single-file executable for Windows x64. No installation or separate .NET runtime is required.

<br>

### Build Requirements
- Windows 10 or Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

<br>

### Build from Source
1. Get the project:
   - **Option 1: Download ZIP** - click the Code → Download ZIP button on GitHub, then extract it to a folder.

   - **Option 2: Clone the repository (requires Git)**
     ```bash
     git clone https://github.com/krzysztof-szczepanik/restaurant-reservation-system.git
     ```

2. Open a terminal in the project root directory.
3. Build and run the application:
   ```bash
   dotnet run --project src/RestaurantReservationSystem.UI
   ```

<br>

Alternatively, if you have Visual Studio installed:
1. Open `RestaurantReservationSystem.slnx`.
2. Set `RestaurantReservationSystem.UI` as the startup project.
3. Build and run the application.

<br>

### Notes
- On the first launch, complete the initial configuration before adding tables and reservations.
- The application creates and manages its local SQLite database automatically.

---

<br>

## 👥 Project Team

This project was developed as a collaborative effort, with each team member responsible for different aspects of the system.

<br>

<div align="center">

<table>
    <tr align="center">
        <th>
            &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
            Name
            &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
        </th>
        <th>
            &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
            Role
            &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
        </th>
        <th>
            &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
            GitHub
            &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
        </th>
    </tr>
    <tr align="center">
        <td>Krzysztof Szczepanik</td>
        <td>Project Lead, System Design &amp; Development</td>
        <td><a href="https://github.com/krzysztof-szczepanik">GitHub</a></td>
    </tr>
    <tr align="center">
        <td>Wiktoria</td>
        <td>Frontend Development</td>
        <td><a href="https://github.com/Wiktoria138252">GitHub</a></td>
    </tr>
    <tr align="center">
        <td>Mateusz</td>
        <td>Backend Development</td>
        <td><a href="https://github.com/MHutny">GitHub</a></td>
    </tr>
</table>

</div>

<br>

---

<br>

## 📄 License
This project is released under the **MIT License**. See the [LICENSE](./LICENSE) file for full details.

<br>

You are free to:
- Use, copy, and modify the code for personal or commercial projects.
- Distribute and sublicense your modifications.

<br>

You must:  
- Include the original license and copyright notice in your distributed code.

<br>

> Including a license in your project is important because it tells others exactly what they **can and cannot do** with your code, protecting both you and anyone who wants to use it.
