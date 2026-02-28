# Use Cases

## UC-1: Accidental Image Deletion Recovery

**Actor:** DevOps Engineer
**Precondition:** Soft-delete tool is deployed and monitoring the production registry
**Trigger:** Engineer accidentally deletes a production image

### Main Flow:
1. Engineer runs `az acr repository delete` on a geo-replicated registry
2. ACR fires a webhook `delete` event to the Azure Function
3. Function receives the event and calls ImportImage API to copy the image to the archive registry
4. Image is tagged with deletion metadata in the archive
5. Engineer realizes the mistake and runs `acr-softdelete list`
6. Engineer identifies the deleted image and runs `acr-softdelete restore --digest <sha>`
7. Image is restored to the production registry with original tags

**Postcondition:** Image is available in the production registry as before

---

## UC-2: Automated Retention Cleanup

**Actor:** System (Timer Trigger)
**Precondition:** Archive registry contains soft-deleted images
**Trigger:** Daily timer fires at 02:00 UTC

### Main Flow:
1. Timer-triggered function queries all images in the archive registry
2. For each image, it reads the `deleted-at` metadata tag
3. If `current_time - deleted_at > retention_days`, the image is permanently deleted
4. Purge results are logged to Application Insights

**Postcondition:** Expired images are permanently removed from the archive

---

## UC-3: Audit Soft-Deleted Images

**Actor:** Security Auditor
**Precondition:** Archive registry has soft-deleted images
**Trigger:** Auditor needs to review deleted images for compliance

### Main Flow:
1. Auditor runs `acr-softdelete list --format json --from 2026-01-01 --to 2026-02-28`
2. CLI queries the archive registry and returns filtered results
3. Auditor reviews deletion timestamps, source repos, and who triggered deletions
4. Auditor exports results for compliance reporting

**Postcondition:** Audit report is generated

---

## UC-4: Configure Tool for New Registry

**Actor:** Platform Admin
**Precondition:** New geo-replicated registry needs soft-delete protection
**Trigger:** Admin onboards a new registry

### Main Flow:
1. Admin runs `acr-softdelete configure --source myprod.azurecr.io --archive myarchive.azurecr.io`
2. CLI registers a webhook on the source registry pointing to the Function App
3. CLI validates connectivity and permissions
4. Admin sets retention policy: `acr-softdelete configure --retention-days 30`

**Postcondition:** New registry is monitored for delete events
