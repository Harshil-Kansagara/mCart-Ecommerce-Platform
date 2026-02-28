resource "google_container_cluster" "primary" {
  name     = "mcart-cluster"
  location = var.region

  remove_default_node_pool = true
  initial_node_count       = 1
  network                  = google_compute_network.main.name
  subnetwork               = google_compute_subnetwork.private.name

  workload_identity_config {
    workload_pool = "${var.project_id}.svc.id.goog"
  }
}

resource "google_container_node_pool" "api_pool" {
  name    = "api-node-pool"
  cluster = google_container_cluster.primary.id

  node_count = 1
  node_config {
    machine_type    = "e2-standard-2"
    preemptible     = false
    service_account = var.gke_sa_email
    oauth_scopes    = ["https://www.googleapis.com/auth/cloud-platform"]
  }
}

resource "google_container_node_pool" "worker_pool" {
  name    = "worker-node-pool"
  cluster = google_container_cluster.primary.id

  autoscaling {
    min_node_count = 0
    max_node_count = 10
  }

  node_config {
    machine_type    = "e2-standard-2"
    spot            = true # High cost savings
    service_account = var.gke_sa_email
    oauth_scopes    = ["https://www.googleapis.com/auth/cloud-platform"]
  }
}