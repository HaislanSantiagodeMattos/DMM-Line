$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\haisl\source\repos\DMM-Line'
$documentPath = Join-Path $taskRoot 'docs\DMM-Line_Arquitetura_e_Integracoes.docx'
$pdfPath = Join-Path $taskRoot 'build\architecture_doc\review.pdf'
$wordApp = New-Object -ComObject Word.Application
$wordApp.Visible = $false
$wordApp.DisplayAlerts = 0
$wordDoc = $null
try {
    $wordDoc = $wordApp.Documents.Open($documentPath, $false, $true)
    $wordDoc.Repaginate()
    $wordDoc.ExportAsFixedFormat($pdfPath, 17)
    Write-Output "PDF renderizado em $pdfPath"
} finally {
    if ($null -ne $wordDoc) { $wordDoc.Close(0) }
    $wordApp.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($wordApp) | Out-Null
}
