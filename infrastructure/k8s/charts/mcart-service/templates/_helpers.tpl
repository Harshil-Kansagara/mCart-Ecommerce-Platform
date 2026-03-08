{{/* Common labels */}}
{{- define "mcart-service.labels" -}}
app.kubernetes.io/name: {{ .Values.serviceName }}
app.Kubernetes.io/instance: {{ .Release.Name }}
platform: mcart
team: {{ .Values.config.team }}
{{- end}}

{{/* Selector labels */}}
{{- define "mcart-service.selectorLabels" -}}
app.kubernetes.io/name: {{ .Values.serviceName }}
app.kubernetes.io/instance: {{ .Release.Name }}
platform: mcart
team: {{ .Values.config.team }}
{{- end}}

{{/* Fullname helper */}}
{{- define "mcart-service.fullname" -}}
{{- .Values.serviceName -}}
{{- end }}
