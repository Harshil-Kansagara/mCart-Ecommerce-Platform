resource "google_cloud_run_v2_service" "storefront" {
  name     = "storefront-ui"
  location = var.region
  project  = var.project_id
  ingress  = "INGRESS_TRAFFIC_INTERNAL_LOAD_BALANCER"

  template {
    containers {
      # Use the official Google Hello-World image as a placeholder
      image = "us-docker.pkg.dev/cloudrun/container/hello"
      ports {
        container_port = 8080 # Hello image listens on 8080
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
