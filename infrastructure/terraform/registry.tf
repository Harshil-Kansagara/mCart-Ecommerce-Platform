resource "google_artifact_registry_repository" "mcart_services" {
  location      = var.region
  repository_id = "mcart-services"
  description   = "Docker repository for mCart microservices"
  format        = "DOCKER"

  docker_config {
    immutable_tags = false
  }
}
