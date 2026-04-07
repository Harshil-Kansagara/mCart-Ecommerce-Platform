# ------------------------------------------------------------------------------
# 1. PUBLIC IDENTITY & SECURITY
# ------------------------------------------------------------------------------
resource "google_compute_global_address" "mcart_public_ip" {
  name = "mcart-global-ip"
}

resource "google_compute_managed_ssl_certificate" "mcart_cert" {
  name = "mcart-production-cert"
  managed {
    # Dynamically links the IP to the nip.io wildcard for SSL validation
    domains = ["${google_compute_global_address.mcart_public_ip.address}.nip.io"]
  }
}

# ------------------------------------------------------------------------------
# 2. LOAD BALANCER BACKENDS
# ------------------------------------------------------------------------------

# Backend A: Cloud CDN for Product Images (GCS Bucket)
resource "google_compute_backend_bucket" "cdn_backend" {
  name        = "mcart-cdn-backend"
  bucket_name = google_storage_bucket.product_images.name
  enable_cdn  = true
  cdn_policy {
    cache_mode       = "CACHE_ALL_STATIC"
    default_ttl      = 3600
    client_ttl       = 3600
    max_ttl          = 86400
    negative_caching = true
  }
  custom_response_headers = [
    "X-Cache-Status: {cdn_cache_status}"
  ]
}

# Backend B: GKE User Service (via Standalone NEG)
resource "google_compute_backend_service" "user_backend" {
  name                  = "mcart-user-backend"
  protocol              = "HTTP"
  load_balancing_scheme = "EXTERNAL_MANAGED"
  timeout_sec           = 30

  security_policy = google_compute_security_policy.mcart_waf.id
  health_checks   = [google_compute_health_check.user_health_check.id]

  backend {
    group                 = google_compute_network_endpoint_group.mcart_user_neg.id
    balancing_mode        = "RATE"
    max_rate_per_endpoint = 1000
  }
}

# Backend : GKE Product Service (via Standalone NEG)
resource "google_compute_backend_service" "product_backend" {
  name                  = "mcart-product-backend"
  protocol              = "HTTP"
  load_balancing_scheme = "EXTERNAL_MANAGED"
  timeout_sec           = 30

  security_policy = google_compute_security_policy.mcart_waf.id
  health_checks   = [google_compute_health_check.product_health_check.id]

  backend {
    group                 = google_compute_network_endpoint_group.mcart_product_neg.id
    balancing_mode        = "RATE"
    max_rate_per_endpoint = 1000
  }
}



# Backend C: Cloud Run Frontend (via Serverless NEG)
resource "google_compute_backend_service" "frontend_backend" {
  name                  = "mcart-frontend-backend"
  protocol              = "HTTP"
  load_balancing_scheme = "EXTERNAL_MANAGED"
  enable_cdn            = true
  security_policy       = google_compute_security_policy.mcart_waf.id

  backend {
    group = google_compute_region_network_endpoint_group.frontend_neg.id
  }
}

# Standard Health Check for GKE Pods
resource "google_compute_health_check" "gke_health_check" {
  name = "mcart-gke-health-check"
  http_health_check {
    port         = 8080
    request_path = "/health/ready"
  }
}

resource "google_compute_health_check" "user_health_check" {
  name = "mcart-user-health-check"
  http_health_check {
    port         = 8080
    request_path = "/users/health/ready"
  }
}

resource "google_compute_health_check" "product_health_check" {
  name = "mcart-product-health-check"
  http_health_check {
    port         = 8080
    request_path = "/products/health/ready"
  }
}

# ------------------------------------------------------------------------------
# 3. ROUTING LOGIC (URL MAPS)
# ------------------------------------------------------------------------------

# PRIMARY URL MAP: Handles HTTPS traffic
resource "google_compute_url_map" "mcart_url_map" {
  name            = "mcart-global-url-map"
  default_service = google_compute_backend_service.frontend_backend.id

  host_rule {
    hosts        = ["*"]
    path_matcher = "mcart-path-matcher"
  }

  path_matcher {
    name            = "mcart-path-matcher"
    default_service = google_compute_backend_service.frontend_backend.id

    path_rule {
      paths   = ["/assets/products/*"]
      service = google_compute_backend_bucket.cdn_backend.id
    }

    path_rule {
      paths   = ["/api/v1/auth/*", "/api/v1/me/", "/api/v1/me/*", "/api/v1/users/*", "/users/health/*", "/users/swagger/*"]
      service = google_compute_backend_service.user_backend.id
    }

    path_rule {
      paths   = ["/api/v1/products/*", "/api/v1/products", "/api/v1/categories/*", "/api/v1/categories", "/products/health/*", "/products/swagger/*"]
      service = google_compute_backend_service.product_backend.id
    }
  }
}

# REDIRECT URL MAP: Forces HTTP to HTTPS
resource "google_compute_url_map" "https_redirect" {
  name = "mcart-https-redirect"
  default_url_redirect {
    https_redirect         = true
    redirect_response_code = "MOVED_PERMANENTLY_DEFAULT"
    strip_query            = false
  }
}

# ------------------------------------------------------------------------------
# 4. PROXIES & FORWARDING RULES
# ------------------------------------------------------------------------------

# HTTPS Entry Point (Port 443)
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

# HTTP Entry Point (Port 80) -> Forces Redirect
resource "google_compute_target_http_proxy" "http_proxy" {
  name    = "mcart-http-proxy"
  url_map = google_compute_url_map.https_redirect.id
}

resource "google_compute_global_forwarding_rule" "http_forwarding_rule" {
  name                  = "mcart-http-forwarding-rule"
  ip_address            = google_compute_global_address.mcart_public_ip.address
  target                = google_compute_target_http_proxy.http_proxy.id
  port_range            = "80"
  load_balancing_scheme = "EXTERNAL_MANAGED"
}

# ------------------------------------------------------------------------------
# 5. GOOGLE API GATEWAY (Managed Gateway)
# ------------------------------------------------------------------------------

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

# ------------------------------------------------------------------------------
# OUTPUTS
# ------------------------------------------------------------------------------
output "mcart_base_url" {
  value = "https://${google_compute_global_address.mcart_public_ip.address}.nip.io"
}
