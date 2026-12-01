# Store KYC Files Locally Behind a Storage Abstraction

KYC document files are stored on local disk for the initial deployment, accessed through an Infrastructure-owned file-storage abstraction with a configurable root outside the repository and web root. This supports the current single-instance deployment while keeping application behavior independent of the storage provider so a later object-storage implementation can replace the local provider.
