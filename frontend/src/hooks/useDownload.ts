import type { DownloadedFile, FileItemModel } from '../api/models';
import { useApi } from '../state/ApiContext';
import { useNotifiedMutation } from './useInvalidatingMutation';

const FALLBACK_FILE_NAME = 'download';

const nameOf = (file: FileItemModel | null): string => file?.name ?? FALLBACK_FILE_NAME;

export function useDownload() {
  const { files, saver } = useApi();
  const save = (result: DownloadedFile): void => saver.save(result.blob, nameOf(result.file));
  return useNotifiedMutation(async (fileId: string) => save(await files.download(fileId)));
}
