# PRIVATE SERVICE CONNECTIVITY (Required for Private IP Cloud SQL & Redis)
resource "google_compute_global_address" "private_ip_address" {
  name          = "mcart-private-ip-address"
  purpose       = "VPC_PEERING"
  address_type  = "INTERNAL"
  prefix_length = 16
  network       = google_compute_network.main.id
}

resource "google_service_networking_connection" "private_vpc_connection" {
  network                 = google_compute_network.main.id
  service                 = "servicenetworking.googleapis.com"
  reserved_peering_ranges = [google_compute_global_address.private_ip_address.name]

  # deletion_policy = "ABANDON"
}

# CLOUD SQL (PostgreSQL 16) - The Transactional System of Record
resource "google_sql_database_instance" "postgres_main" {
  name                = "mcart-db-instance"
  database_version    = "POSTGRES_16"
  region              = var.region
  deletion_protection = false

  settings {
    tier              = var.db_instance_tier
    availability_type = "ZONAL"

    ip_configuration {
      ipv4_enabled    = false
      private_network = google_compute_network.main.id
    }

    backup_configuration {
      enabled                        = true
      start_time                     = "02:00"
      point_in_time_recovery_enabled = true
    }
  }

  depends_on = [google_service_networking_connection.private_vpc_connection]
}

resource "google_sql_database" "user_db" {
  name     = "user_db"
  instance = google_sql_database_instance.postgres_main.name
}

# CLOUD MEMORYSTORE (Redis) - High-Speed Session & Cache
resource "google_redis_instance" "session_cache" {
  name           = "mcart-redis-cache"
  tier           = "BASIC"
  memory_size_gb = 1
  region         = var.region

  authorized_network = google_compute_network.main.id
  connect_mode       = "PRIVATE_SERVICE_ACCESS"

  redis_version = "REDIS_7_0"
  display_name  = "MCart User Session Cache"

  depends_on = [google_service_networking_connection.private_vpc_connection]
}

# CLOUD PUB/SUB - The Event-Driven Backbone (Saga & Outbox)
resource "google_pubsub_topic" "user_events" {
  name = "user-domain-events"

  labels = {
    domain = "user"
  }
}

# CLOUD STORAGE (GCS) - Static Assets & Images
resource "google_storage_bucket" "product_images" {
  name          = "${var.project_id}-product-assets"
  location      = var.region
  force_destroy = true # Only for demo purposes

  public_access_prevention    = "inherited"
  uniform_bucket_level_access = true

  # Performance: Auto-host images as public via CDN
  website {
    main_page_suffix = "index.html"
    not_found_page   = "404.html"
  }
}

resource "google_storage_bucket_iam_member" "public_read" {
  bucket = google_storage_bucket.product_images.name
  role   = "roles/storage.objectViewer"
  member = "allUsers"
}

# Elastic Search
resource "google_compute_instance" "elasticsearch_node" {
  name         = "mcart-search-engine"
  machine_type = "e2-highmem-4"
  zone         = "${var.region}-a"

  boot_disk {
    initialize_params {
      image = "debian-cloud/debian-11"
      size  = 50
      type  = "pd-ssd"
    }
  }

  network_interface {
    network    = google_compute_network.main.id
    subnetwork = google_compute_subnetwork.private.id
  }

  labels = {
    service = "search-discovery"
  }
}

#mongodb atlas project
resource "mongodbatlas_project" "mcart_project" {
  name   = "MCart-Ecom-Platform"
  org_id = var.mongodb_atlas_org_id
}

#mongodb cluster on GCP Infrastructure
resource "mongodbatlas_cluster" "product_catalog" {
  project_id = mongodbatlas_project.mcart_project.id
  name       = "mcart-product-cluster"

  provider_name               = "TENANT"
  provider_instance_size_name = "M0"
  provider_region_name        = "CENTRAL_US"

  mongo_db_major_version       = "7.0"
  auto_scaling_compute_enabled = false
  backing_provider_name        = "GCP"
}

# Create the Database User for the Product Service
resource "mongodbatlas_database_user" "product_svc_user" {
  username           = "mcart_product_svc"
  password           = var.mongodb_db_password
  project_id         = mongodbatlas_project.mcart_project.id
  auth_database_name = "admin"

  roles {
    role_name     = "readWrite"
    database_name = "mcart_product_catalog_dev"
  }

  roles {
    role_name     = "dbAdmin"
    database_name = "mcart_product_catalog_dev"
  }
}

# resource "mongodbatlas_network_container" "atlas_container" {
#   project_id       = mongodbatlas_project.mcart_project.id
#   atlas_cidr_block = "192.168.248.0/21"
#   provider_name    = "GCP"
#   regions          = ["CENTRAL_US"]
# }

# # Network Peering
# resource "mongodbatlas_network_peering" "gcp_peering" {
#   project_id     = mongodbatlas_project.mcart_project.id
#   container_id   = mongodbatlas_cluster.product_catalog.container_id
#   provider_name  = "GCP"
#   network_name   = google_compute_network.main.name
#   gcp_project_id = var.project_id
# }

# resource "google_compute_network_peering" "mongo_peering" {
#   name         = "mcart-mongodb-peering"
#   network      = google_compute_network.main.self_link
#   peer_network = "projects/${mongodbatlas_network_peering.gcp_peering.atlas_gcp_project_id}/global/networks/${mongodbatlas_network_peering.gcp_peering.atlas_vpc_name}"
#   # peer_network = "projects/p-rrtdke5edsvmjjpzbeuhbiwy/global/networks/nt-69b148749e20e00ef9e18741-kljk6xi5"

#   depends_on = [
#     mongodbatlas_network_container.atlas_container
#   ]
# }

resource "google_pubsub_subscription" "product_sync_sub" {
  name  = "product-search-sync-sub"
  topic = google_pubsub_topic.user_events.name
}
