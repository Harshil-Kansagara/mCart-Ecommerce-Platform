# Create VPC
resource "google_compute_network" "main" {
  name                    = "mcart-vpc"
  auto_create_subnetworks = false
}

# Create Subnet for GKE and DBs
resource "google_compute_subnetwork" "private" {
  name          = "mcart-private-subnet"
  ip_cidr_range = "10.0.1.0/24"
  region        = var.region
  network       = google_compute_network.main.id

  private_ip_google_access = true
}

# NAT Gateway: Allows private pods to pull Docker images/Social Auth without Public IPs
resource "google_compute_router" "router" {
  name    = "mcart-router"
  network = google_compute_network.main.id
  region  = var.region
}

resource "google_compute_router_nat" "nat" {
  name                               = "mcart-nat"
  router                             = google_compute_router.router.name
  region                             = var.region
  nat_ip_allocate_option             = "AUTO_ONLY"
  source_subnetwork_ip_ranges_to_nat = "ALL_SUBNETWORKS_ALL_IP_RANGES"
}

# Allow Google Health Check Probes to reach GKE Pods
resource "google_compute_firewall" "allow_health_checks" {
  name      = "mcart-allow-health-checks"
  direction = "INGRESS"
  network   = google_compute_network.main.id
  priority  = 1000

  source_ranges = ["130.211.0.0/22", "35.191.0.0/16"]

  allow {
    protocol = "tcp"
    ports    = ["8080"]
  }

  target_tags = ["gke-mcart-cluster"]
}
