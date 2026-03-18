resource "google_cloud_run_v2_service" "storefront" {
  name     = "storefront-ui"
  location = var.region
  project  = var.project_id
  ingress  = "INGRESS_TRAFFIC_INTERNAL_LOAD_BALANCER"

  template {
    containers {
      image = "${var.region}-docker.pkg.dev/${var.project_id}/mcart-services/storefront-ui:latest"
      ports {
        container_port = 80
      }
    }
  }
}

resource "google_compute_region_network_endpoint_group" "frontend_neg" {
  name                  = "mcart-frontend-neg"
  network_endpoint_type = "SERVERLESS"
  region                = var.region
  cloud_run {
    service = google_cloud_run_v2_service.storefront.name
  }
}

resource "google_cloud_run_v2_service_iam_member" "public_access" {
  location = google_cloud_run_v2_service.storefront.location
  name     = google_cloud_run_v2_service.storefront.name
  role     = "roles/run.invoker"
  member   = "allUsers"
}
