$seedData = Get-Content -Path "Data\SeedData.json" -Raw
$response = Invoke-RestMethod -Uri "http://localhost:5261/api/knowledge/upsert-batch" `
    -Method Post `
    -ContentType "application/json" `
    -Body $seedData

Write-Host "Seed data uploaded successfully!"
Write-Host $response
