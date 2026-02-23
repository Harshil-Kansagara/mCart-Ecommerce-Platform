## Project Objective
MCart is a high-concurrency, B2C e-commerce engine designed specifically for the Men's and Women's fashion industry. The platform is architected to sustain **100k+ concurrent users** during "Flash Sale" events while maintaining strict data integrity and sub-second response times.

## Architectural Pillars
* **Event-Driven Microservices:** Deployed on Regional GKE using the **Saga Orchestration Pattern** for distributed transactions.
* **Polyglot Persistence:** Utilizing **PostgreSQL** for transactional integrity (ACID) and **MongoDB** for flexible fashion catalog metadata (Attribute Pattern).
* **CQRS & Discovery:** Command Query Responsibility Segregation using **Elasticsearch** for low-latency fuzzy search and faceted filtering.
* **Defense-in-Depth:** Identity federation via OIDC, JWT with **Security Stamp (TokenValidAfter)** revocation, and Edge protection via Google Cloud Armor (WAF).
