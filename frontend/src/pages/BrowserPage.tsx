import Alert from '@mui/material/Alert';
import CircularProgress from '@mui/material/CircularProgress';
import { AddFab } from '../components/AddFab';
import { ApprovalBanner } from '../components/ApprovalBanner';
import { BreadcrumbsBar } from '../components/BreadcrumbsBar';
import { BrowserDialogs } from '../components/BrowserDialogs';
import { FileList } from '../components/FileList';
import { FolderToolbar } from '../components/FolderToolbar';
import { FolderUploadDialogs } from '../components/FolderUploadDialogs';
import { ItemContextMenu } from '../components/ItemContextMenu';
import { SelectionBar } from '../components/SelectionBar';
import { UploadDropzone } from '../components/UploadDropzone';
import { UploadPanel } from '../components/UploadPanel';
import { UploadProgressList } from '../components/UploadProgressList';
import { errorMessageOf } from '../errors/ErrorMessageResolver';
import { useBrowserPage } from '../hooks/useBrowserPage';

export function BrowserPage() {
  const { view, approved, upload, folderUpload, entry, ui, newFolder } = useBrowserPage();
  const failure = view.error === null ? null : <Alert severity="error">{errorMessageOf(view.error)}</Alert>;
  return (
    <>
      <BreadcrumbsBar chain={view.chain} onOpen={ui.route.openFolder} />
      <ApprovalBanner approved={approved} />
      {failure}
      <FolderToolbar entry={entry} onNewFolder={newFolder} />
      <UploadDropzone entry={entry} />
      <UploadPanel state={folderUpload.state} onCancel={folderUpload.cancel} onRetry={folderUpload.retry} onDismiss={folderUpload.dismiss} />
      <UploadProgressList items={upload.items} onCancel={upload.cancel} />
      <SelectionBar count={ui.selection.selected.size} onClear={ui.selection.clear} onDelete={ui.deleteSelected} />
      {view.isLoading ? <CircularProgress aria-label="Loading folder" /> : (
        <FileList items={view.items} selected={ui.selection.selected} canCreate={entry.enabled} onNewFolder={newFolder} onPrimary={ui.onPrimary} onToggle={ui.selection.toggle} onMenu={ui.menu.open} />
      )}
      <AddFab entry={entry} onNewFolder={newFolder} />
      <ItemContextMenu target={ui.menu.target} canCreate={entry.enabled} onClose={ui.menu.close} onNewFolder={ui.menu.onNewFolder} onRename={ui.menu.onRename} onMove={ui.menu.onMove} onDelete={ui.menu.onDelete} onDownload={ui.menu.onDownload} />
      <BrowserDialogs dialog={ui.dialogs.dialog} folderId={view.folderId} onClose={ui.dialogs.close} onCreated={ui.onCreated} onDeleted={() => { ui.dialogs.close(); ui.selection.clear(); }} />
      <FolderUploadDialogs pending={folderUpload.pending} onConfirmPrecheck={folderUpload.confirmPrecheck} onChooseMode={folderUpload.chooseMode} onCancel={folderUpload.cancelReview} />
    </>
  );
}
