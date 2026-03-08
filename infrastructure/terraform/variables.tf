variable "project_id" {
  description = "The ID of the GCP Project where resources will be deployed."
  type        = string
}

variable "region" {
  description = "The primary region for the MCart infrastructure (High-Availability)."
  type        = string
  default     = "us-central1"
}

variable "dr_region" {
  description = "The secondary disaster recovery region (e.g., us-east1) physically isolated from the primary."
  type        = string
  default     = "us-east1"
}

variable "environment" {
  description = "Deployment environment (e.g., development, staging, production)."
  type        = string
  default     = "development"
}

variable "gke_cluster_name" {
  description = "The name of the Regional GKE Cluster."
  type        = string
  default     = "mcart-cluster"
}

variable "gke_sa_email" {
  description = "The service account email for the GKE nodes to use."
  type        = string
}

variable "vpc_name" {
  description = "The name of the custom VPC network."
  type        = string
  default     = "mcart-vpc"
}

variable "db_instance_tier" {
  description = "The machine type for the Cloud SQL instance."
  type        = string
  default     = "db-f1-micro" # Smallest tier for dev; change for production
}

variable "mongodb_atlas_public_key" {
  description = "The public API key for the MongoDB Atlas programmatic interface, used for cluster orchestration."
  type        = string
}

variable "mongodb_atlas_private_key" {
  description = "The private API key for MongoDB Atlas. Sensitive: Should be injected via GitHub Secrets."
  type        = string
  sensitive   = true
}

variable "mongodb_atlas_org_id" {
  description = "The unique identifier of the MongoDB Atlas Organization where the project and cluster will reside."
  type        = string
}

variable "mongodb_db_password" {
  description = "The administrative password for the Product Service database user in MongoDB Atlas."
  type        = string
  sensitive   = true
}

variable "gke_neg_id" {
  description = "The ID of the GKE Network Endpoint Group. Usually created by GKE Service/Ingress."
  type        = string
}

variable "github_repository" {
  description = "The GitHub repository in 'owner/repo' format. This is used for Workload Identity Federation."
  type        = string
}