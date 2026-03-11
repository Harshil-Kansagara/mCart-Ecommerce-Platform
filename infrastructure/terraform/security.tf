#secret manager
resource "google_secret_manager_secret" "db_secrets" {
  for_each  = toset(["USER_DB_CONNECTION_STRING", "JWT_PRIMARY_SECRET", "REDIS_CONNECTION_STRING", "FACEBOOK_APP_ID", "FACEBOOK_APP_SECRET", "TWITTER_CLIENT_ID", "TWITTER_CLIENT_SECRET", "TWITTER_BEARER_TOKEN", "GOOGLE_CLIENT_SECRET"])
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
    priority = 1000
    match {
      expr {
        expression = "evaluatePreconfiguredExpr('sqli-v33-stable')"
      }
    }
  }

  # Default rule: Allow all other traffic
  rule {
    action   = "allow"
    priority = 2147483647
    match {
      versioned_expr = "SRC_IPS_V1"
      config {
        src_ip_ranges = ["*"]
      }
    }
    description = "Default allow rule"
  }
}

# Create a GCP Service Account for the CSI Driver
resource "google_service_account" "secrets_reader" {
  account_id   = "mcart-secrets-reader"
  display_name = "Service Account for K8s Secrets CSI Driver"
}

# Grant permission to read Secret Manager
resource "google_project_iam_member" "secrets_access" {
  project = var.project_id
  role    = "roles/secretmanager.secretAccessor"
  member  = "serviceAccount:${google_service_account.secrets_reader.email}"
}

# Allow K8s to act as this GCP Service Account (Workload Identity)
resource "google_service_account_iam_member" "wif_binding" {
  service_account_id = google_service_account.secrets_reader.name
  role               = "roles/iam.workloadIdentityUser"
  member             = "serviceAccount:${var.project_id}.svc.id.goog[kube-system/csi-secrets-store-provider-gcp]"
}

# The Identity that GitHub Actions will use
# resource "google_service_account" "github_actions" {
#   account_id   = "mcart-github-deployer"
#   display_name = "Service Account for GitHub Actions"
# }

# Allow the WIF Pool to act as this Service Account
# resource "google_service_account_iam_member" "github_wif_binding" {
#   service_account_id = google_service_account.github_actions.name
#   role               = "roles/iam.workloadIdentityUser"
#   # Replace with your actual repo path
#   member = "principalSet://iam.googleapis.com/projects/${var.project_id}/locations/global/workloadIdentityPools/mcart-github-pool/attribute.repository/${var.github_repository}"
# }
