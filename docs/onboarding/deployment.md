# Deployment

This repo itself does not contain any orchestration for any public facing deployment. It has, however, basic dockerfile configuration for the web application. This was done deliberately as to assure proper decoupling between the project itself and how it's to be deployed.

As of `2026/11/21`, orchestration is handled by a separate local TeamCity instance, containing deployment configs and scripts, which is then deployed to a GCP VM instance.