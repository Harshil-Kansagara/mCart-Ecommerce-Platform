resource "helm_release" "secrets_csi_driver" {
  name       = "csi-secrets-store"
  repository = "https://googlecloudplatform.github.io/secrets-store-csi-driver-provider-gcp/charts"
  chart      = "gcp-secrets-store-csi-driver"
  namespace  = "kube-system"
}
