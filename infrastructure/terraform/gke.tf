resource "google_container_cluster" "primary" {
  provider = google-beta
  name     = var.gke_cluster_name
  location = var.region
  node_locations = [
    "${var.region}-a"
  ]

  deletion_protection      = false
  remove_default_node_pool = true
  initial_node_count       = 1
  network                  = google_compute_network.main.name
  subnetwork               = google_compute_subnetwork.private.name

  workload_identity_config {
    workload_pool = "${var.project_id}.svc.id.goog"
  }

  monitoring_config {
    enable_components = ["SYSTEM_COMPONENTS"]
    managed_prometheus {
      enabled = true
    }
  }

  logging_config {
    enable_components = ["SYSTEM_COMPONENTS", "WORKLOADS"]
  }

  secret_manager_config {
    enabled = true
  }
}

resource "google_container_node_pool" "api_pool" {
  name           = "api-node-pool"
  cluster        = google_container_cluster.primary.id
  node_locations = ["${var.region}-a"]

  node_count = 1
  node_config {
    machine_type    = "e2-standard-2"
    preemptible     = false
    service_account = var.gke_sa_email
    workload_metadata_config {
      mode = "GKE_METADATA"
    }
    tags         = ["mcart-gke-node"]
    oauth_scopes = ["https://www.googleapis.com/auth/cloud-platform"]
  }
}

resource "google_container_node_pool" "worker_pool" {
  name    = "worker-node-pool"
  cluster = google_container_cluster.primary.id

  autoscaling {
    min_node_count = 0
    max_node_count = 3
  }

  node_config {
    machine_type    = "e2-standard-2"
    spot            = true # High cost savings
    service_account = var.gke_sa_email
    workload_metadata_config {
      mode = "GKE_METADATA"
    }
    oauth_scopes = ["https://www.googleapis.com/auth/cloud-platform"]
  }
}

resource "google_compute_network_endpoint_group" "mcart_user_neg" {
  name                  = "mcart-user-neg"
  network               = google_compute_network.main.id
  subnetwork            = google_compute_subnetwork.private.id
  default_port          = 8080
  zone                  = "${var.region}-a"
  network_endpoint_type = "GCE_VM_IP_PORT"
  description           = "NEG for mcart-api/user-service port 80"
}

resource "google_compute_network_endpoint_group" "mcart_product_neg" {
  name                  = "mcart-product-neg"
  network               = google_compute_network.main.id
  subnetwork            = google_compute_subnetwork.private.id
  default_port          = 8080
  zone                  = "${var.region}-a"
  network_endpoint_type = "GCE_VM_IP_PORT"
  description           = "NEG for mcart-api/product-service port 80"
}
