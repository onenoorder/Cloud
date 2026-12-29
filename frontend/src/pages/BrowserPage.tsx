import Alert from '@mui/material/Alert';
import CircularProgress from '@mui/material/CircularProgress';
import { AddFab } from '../components/AddFab';
import { BreadcrumbsBar } from '../components/BreadcrumbsBar';
import { BrowserDialogs } from '../components/BrowserDialogs';
import { FileList } from '../components/FileList';
import { ItemContextMenu } from '../components/ItemContextMenu';
import { SelectionBar } from '../components/SelectionBar';
import { UploadDropzone } from '../components/UploadDropzone';
import { UploadProgressList } from '../components/UploadProgressList';
import { errorMessageOf } from '../errors/ErrorMessageResolver';
import { useBrowserInteractions } from '../hooks/useBrowserInteractions';
import { useBrowserView } from '../hooks/useBrowserView';
import { useUpload } from '../hooks/useUpload';

export function BrowserPage() {
  const view = useBrowserView();
  const upload = useUpload(view.folderId);
  const ui = useBrowserInteractions(view.folderId, view.items);
  const failure = view.error === null ? null : <Alert severity="error">{errorMessageOf(view.error)}</Alert>;
  return (
    <>
      <BreadcrumbsBar chain={view.chain} onOpen={ui.route.openFolder} />
      {failure}
      <UploadDropzone onFiles={upload.addFiles} disabled={view.folderId === undefined} />
      <UploadProgressList items={upload.items} onCancel={upload.cancel} />
      <SelectionBar count={ui.selection.selected.size} onClear={ui.selection.clear} onDelete={ui.deleteSelected} />
      {view.isLoading ? <CircularProgress aria-label="Loading folder" /> : (
        <FileList items={view.items} selected={ui.selection.selected} onPrimary={ui.onPrimary} onToggle={ui.selection.toggle} onMenu={ui.menu.open} />
      )}
      <AddFab onFiles={upload.addFiles} onNewFolder={() => ui.dialogs.open({ type: 'create' })} />
      <ItemContextMenu target={ui.menu.target} onClose={ui.menu.close} onRename={ui.menu.onRename} onMove={ui.menu.onMove} onDelete={ui.menu.onDelete} onDownload={ui.menu.onDownload} />
      <BrowserDialogs dialog={ui.dialogs.dialog} folderId={view.folderId} onClose={ui.dialogs.close} onDeleted={() => { ui.dialogs.close(); ui.selection.clear(); }} />
    </>
  );
}
