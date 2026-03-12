{{/* Common labels */}}
{{- define "mcart-service.labels" -}}
app.kubernetes.io/name: {{ include "mcart-service.fullname" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
{{- if .Chart.AppVersion }}
app.kubernetes.io/version: {{ .Chart.AppVersion | quote }}
{{- end }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
platform: mcart
team: {{ .Values.config.team | default "fashion-core" }}
{{- end }}

{{/* Selector labels */}}
{{- define "mcart-service.selectorLabels" -}}
app.kubernetes.io/name: {{ include "mcart-service.fullname" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end }}

{{/* Fullname helper */}}
{{- define "mcart-service.fullname" -}}
{{- .Values.serviceName | default .Chart.Name -}}
{{- end }}
