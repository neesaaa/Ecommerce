# 🛒 Ecommerce API  

Backend for an **e-commerce platform** built with **C# 13 / .NET 9**, designed with **Onion Architecture** for clean separation of concerns.  
Features **Redis-backed baskets**, **JWT auth**, and the **Specification Pattern** for powerful, reusable queries.  

---

## ⚡ Basket in Redis  
- Stores customer baskets in **Redis** for fast, scalable access.  
- Uses `StackExchange.Redis` with JSON serialization.  
- Supports create, update, retrieve, and delete with **30-day persistence**.  

---

## 📐 Specification Pattern  
- Encapsulates query logic into **reusable specification classes**.  
- Enables filtering, sorting, pagination, and eager-loading of related entities.  
- Keeps repositories clean and business logic testable.  

---

## 🏗️ Onion Architecture  

```text
+--------------------+
|   Presentation     |  -> REST API (Controllers)
+--------------------+
          |
+--------------------+
|   Application      |  -> Services, Specifications
+--------------------+
          |
+--------------------+
|     Domain         |  -> Entities, Interfaces
+--------------------+
          |
+--------------------+
|  Infrastructure    |  -> EF Core, Redis, JWT
+--------------------+
