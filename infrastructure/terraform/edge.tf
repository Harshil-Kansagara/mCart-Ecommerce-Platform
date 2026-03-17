# 1. Public Identity & Security
resource "google_compute_global_address" "mcart_public_ip" {
  name = "mcart-global-ip"
}

resource "google_compute_managed_ssl_certificate" "mcart_cert" {
  name = "mcart-production-cert"

  managed {
    domains = ["api.mcart.com", "shop.mcart.com"]
  }
}

# Load Balancer backends
# Backend A: Cloud CDN for Product Images (linked to GCS Bucket)
resource "google_compute_backend_bucket" "cdn_backend" {
  name        = "mcart-cdn-backend"
  bucket_name = google_storage_bucket.product_images.name
  enable_cdn  = true

  cdn_policy {
    cache_mode       = "CACHE_ALL_STATIC"
    default_ttl      = 3600 # 1 Hour
    client_ttl       = 3600
    max_ttl          = 86400 # 24 Hours
    negative_caching = true
  }
}

# Backend B: GKE API's (Linked to the GKE Network Endpoint Group - NEG)
resource "google_compute_backend_service" "user_backend" {
  name                  = "mcart-user-backend"
  protocol              = "HTTP"
  load_balancing_scheme = "EXTERNAL_MANAGED"
  timeout_sec           = 30
  enable_cdn            = false

  security_policy = google_compute_security_policy.mcart_waf.id
  health_checks   = [google_compute_health_check.gke_health_check.id]

  backend {
    group                 = google_compute_network_endpoint_group.mcart_user_neg.id
    balancing_mode        = "RATE"
    max_rate_per_endpoint = 1000
  }
}

# Standard Health Check for the LB to verify Pod availability
resource "google_compute_health_check" "gke_health_check" {
  name = "mcart-gke-health-check"
  http_health_check {
    port         = 8080
    request_path = "/health/ready"
  }
}

# Global Routing
resource "google_compute_url_map" "mcart_url_map" {
  name            = "mcart-global-url-map"
  default_service = google_compute_backend_service.user_backend.id # TODO: change it later to a backend bucket or another backend service for non-API traffic

  host_rule {
    hosts        = ["*"]
    path_matcher = "mcart-path-matcher"
  }

  path_matcher {
    name            = "mcart-path-matcher"
    default_service = google_compute_backend_service.user_backend.id

    path_rule {
      paths   = ["/assets/*", "/images/*"]
      service = google_compute_backend_bucket.cdn_backend.id
    }

    path_rule {
      paths   = ["/api/v1/auth/*", "/api/v1/me/*", "/health/*", "/swagger/*", "/api/v1/users/*"]
      service = google_compute_backend_service.user_backend.id
    }

    # Future: Add path_rule for /api/v1/product/* pointing to product_backend
  }
}

resource "google_compute_target_http_proxy" "http_proxy" {
  name    = "mcart-http-proxy"
  project = var.project_id
  url_map = google_compute_url_map.mcart_url_map.id
}

resource "google_compute_global_forwarding_rule" "http_forwarding_rule" {
  name                  = "mcart-http-forwarding-rule"
  project               = var.project_id
  ip_address            = google_compute_global_address.mcart_public_ip.address
  target                = google_compute_target_http_proxy.http_proxy.id
  port_range            = "80"
  load_balancing_scheme = "EXTERNAL_MANAGED"
}

# HTTPS Proxy & Forwarding Rule
resource "google_compute_target_https_proxy" "https_proxy" {
  name             = "mcart-https-proxy"
  url_map          = google_compute_url_map.mcart_url_map.id
  ssl_certificates = [google_compute_managed_ssl_certificate.mcart_cert.id]
}

resource "google_compute_global_forwarding_rule" "https_forwarding_rule" {
  name                  = "mcart-https-forwarding-rule"
  ip_address            = google_compute_global_address.mcart_public_ip.address
  target                = google_compute_target_https_proxy.https_proxy.id
  port_range            = "443"
  load_balancing_scheme = "EXTERNAL_MANAGED"
}


# Google API Gateway
resource "google_api_gateway_api" "mcart_api" {
  provider     = google-beta
  api_id       = "mcart-api"
  display_name = "MCart API Gateway"
}

resource "google_api_gateway_api_config" "mcart_api_cfg" {
  provider      = google-beta
  api           = google_api_gateway_api.mcart_api.api_id
  api_config_id = "mcart-config-v1"

  openapi_documents {
    document {
      path     = "openapi-spec.yml"
      contents = filebase64("${path.module}/../gateway/openapi-spec.yml")
    }
  }

  lifecycle {
    create_before_destroy = true
  }
}

resource "google_api_gateway_gateway" "mcart_gw" {
  provider   = google-beta
  api_config = google_api_gateway_api_config.mcart_api_cfg.id
  gateway_id = "mcart-gateway"
  region     = var.region
}

# resource "google_compute_region_network_endpoint_group" "fe_serverless_neg" {
#   name                  = "mcart-fe-serverless-neg"
#   network_endpoint_type = "SERVERLESS"
#   region                = var.region
#   cloud_run {
#     service = google_cloud_run_service.frontend_service.name
#   }
# }
