#secret manager
resource "google_secret_manager_secret" "db_secrets" {
  for_each  = toset(["POSTGRES_URI", "MONGODB_URI", "ELASTICSEARCH_URI", "REDIS_URI", "JWT_SECRET", "FB_APP_SECRET", "DB_PASSWORD"])
  secret_id = each.key

  replication {
    user_managed {
      replicas {
        location = var.region
      }
    }
  }
}

# Cloud armor
resource "google_compute_security_policy" "mcart_waf" {
  name        = "mcart-edge-security-policy"
  description = "Security policy to protect MCart from SQLi and DDoS attacks"

  # Rule: Block common SQL Injection attempts
  rule {
    action   = "deny(403)"
    priority = "1000"
    match {
      expr {
        expression = "evaluatePreconfiguredExpr('sqli-v33-stable')"
      }
    }
    description = "OWASP SQL Injection prevention"
  }

  # Default rule: Allow all other traffic
  rule {
    action   = "allow"
    priority = "2147483647"
    match {
      config {
        src_ip_ranges = ["*"]
      }
    }
    description = "Default allow rule"
  }
}