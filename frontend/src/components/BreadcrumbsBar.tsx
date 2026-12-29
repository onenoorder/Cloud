import HomeIcon from '@mui/icons-material/Home';
import Breadcrumbs from '@mui/material/Breadcrumbs';
import Link from '@mui/material/Link';
import Typography from '@mui/material/Typography';
import type { FolderModel } from '../api/models';

export interface BreadcrumbsBarProps {
  readonly chain: readonly FolderModel[];
  readonly onOpen: (folderId: string) => void;
}

const labelOf = (folder: FolderModel): string => (folder.isRoot ? 'My files' : folder.name);

export function BreadcrumbsBar({ chain, onOpen }: BreadcrumbsBarProps) {
  const ancestors = chain.slice(0, -1);
  const current = chain[chain.length - 1];
  return (
    <Breadcrumbs aria-label="Breadcrumb" sx={{ mb: 1 }}>
      {ancestors.map((folder) => (
        <Link key={folder.id} component="button" type="button" underline="hover" color="primary" onClick={() => onOpen(folder.id)} sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5 }}>
          {folder.isRoot ? <HomeIcon fontSize="small" /> : null}
          {labelOf(folder)}
        </Link>
      ))}
      <Typography color="text.primary" aria-current="page">
        {current === undefined ? '' : labelOf(current)}
      </Typography>
    </Breadcrumbs>
  );
}
