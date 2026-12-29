import { useParams } from 'react-router-dom';
import type { NavigateFunction } from 'react-router-dom';

export function useFolderRoute(navigate: NavigateFunction) {
  const { folderId } = useParams();
  const openFolder = (id: string) => navigate(`/folders/${id}`);
  return { currentFolderId: folderId, openFolder };
}
