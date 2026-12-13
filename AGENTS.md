# NostalgicPlayer maintenance

Before publishing a Windows build, review the changed paths for avoidable work, especially per-track loops, UI rebuilds, buffering, and file access. Measure suspected bottlenecks on representative input and check that output and existing workflows still behave as intended. Record verification and known limits in DEVELOPMENT-LOG.md.

Build and validate release assets with scripts/Publish-Windows.ps1. Run the package from its root executable and smoke-test the paths changed in that release before uploading. The package root has only the native executable and optional README as files. Runtime files and plug-ins live under app.
