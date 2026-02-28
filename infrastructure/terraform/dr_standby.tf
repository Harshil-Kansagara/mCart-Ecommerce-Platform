# Disaster Recovery: Cloud SQL Replica (US-EAST1)
resource "google_sql_database_instance" "postgres_replica" {
  name                 = "mcart-db-replica-us-east1"
  database_version     = "POSTGRES_16"
  region               = var.dr_region
  master_instance_name = google_sql_database_instance.postgres_main.name

  replication_cluster {
    psa_write_endpoint = true
  }

  settings {
    tier              = var.db_instance_tier
    availability_type = "ZONAL"

    ip_configuration {
      ipv4_enabled    = false
      private_network = google_compute_network.main.id
    }

    backup_configuration {
      enabled = false
    }
  }

  depends_on = [google_sql_database_instance.postgres_main]
}