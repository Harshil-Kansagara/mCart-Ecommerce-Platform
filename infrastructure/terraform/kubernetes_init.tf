resource "kubernetes_namespace" "mcart_namespaces" {
  for_each = toset(["mcart-api", "mcart-workers", "mcart-infra"])
  metadata {
    name = each.key
    labels = {
      platform = "mcart"
    }
  }

  depends_on = [google_container_node_pool.api_pool]
}

resource "helm_release" "keda" {
  name       = "keda"
  repository = "https://kedacore.github.io/charts"
  chart      = "keda"
  namespace  = "mcart-infra"
  depends_on = [kubernetes_namespace.mcart_namespaces]
}

resource "helm_release" "nginx_ingress" {
  name             = "ingress-nginx"
  repository       = "https://kubernetes.github.io/ingress-nginx"
  chart            = "ingress-nginx"
  namespace        = "mcart-infra"
  create_namespace = true

  set {
    name  = "controller.service.loadBalancerIP"
    value = google_compute_global_address.mcart_public_ip.address
  }

  timeout = 900 # Increase timeout for large clusters
  wait    = false

  depends_on = [kubernetes_namespace.mcart_namespaces]
}

resource "kubernetes_config_map" "otel_collector_conf" {
  metadata {
    name      = "otel-collector-conf"
    namespace = "mcart-infra"
  }
  data = {
    "otel-config.yaml" = file("${path.module}/../k8s/otel-collector-config.yml")
  }

  depends_on = [kubernetes_namespace.mcart_namespaces]
}
